using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;

namespace TelegramBotBase.Base;

internal sealed class WebhookReceiver
{
    internal const string SecretHeader = "X-Telegram-Bot-Api-Secret-Token";
    private const int MaxSecretLength = 256;
    private const int RecentUpdateLimit = 4096;

    private readonly string _url;
    private readonly bool _acceptPublicHost;
    private readonly string _secretToken;
    private readonly byte[] _secretBytes;
    private readonly int? _maxConnections;
    private readonly bool _deleteOnStop;
    private readonly Func<InputFileStream> _certificateFactory;

    private readonly Dictionary<long, DeviceUpdates> _devices = new();
    private readonly HashSet<int> _completedUpdates = new();
    private readonly Queue<int> _completionOrder = new();
    private WebhookHttpListener _listener;
    private bool _acceptingUpdates;
    private TaskCompletionSource<bool> _drained;

    internal WebhookReceiver(string url, string secretToken, int? maxConnections, bool deleteOnStop,
                             Func<InputFileStream> certificateFactory, string listenUrl, bool acceptPublicHost)
    {
        _url = url;
        ListenUrl = listenUrl;
        _acceptPublicHost = acceptPublicHost;
        _secretToken = secretToken;
        _secretBytes = Encoding.UTF8.GetBytes(secretToken ?? string.Empty);
        _maxConnections = maxConnections;
        _deleteOnStop = deleteOnStop;
        _certificateFactory = certificateFactory;
    }

    internal string ListenUrl { get; }
    internal string ListenerPrefix { get; private set; }
    internal string PublicHostPrefix { get; private set; }
    internal IPAddress LocalAddress { get; private set; }
    internal string Path => new Uri(_url).AbsolutePath;

    internal void Validate(ICollection<string> errors)
    {
        if (!Uri.TryCreate(_url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            errors.Add("Webhook URL must be an absolute HTTPS URL.");
        }

        if (ListenUrl != null && !TrySetListenerPrefix())
        {
            errors.Add("Webhook listener must be an HTTP address with a nonzero port and no credentials, path, query or fragment.");
        }

        if (_acceptPublicHost)
        {
            if (ListenerPrefix == null || !Uri.TryCreate(ListenUrl, UriKind.Absolute, out var address) ||
                !IPAddress.TryParse(address.DnsSafeHost, out var local) ||
                !IPAddress.IsLoopback(local) || uri?.HostNameType != UriHostNameType.Dns)
            {
                errors.Add("Accepting the public Host requires a loopback IP listener and a public DNS hostname.");
            }
            else
            {
                LocalAddress = local;
                var port = address.Port;
                PublicHostPrefix = new UriBuilder(Uri.UriSchemeHttp, uri.IdnHost, port).Uri.AbsoluteUri;
            }
        }

        if (string.IsNullOrEmpty(_secretToken) || _secretToken.Length > MaxSecretLength ||
            _secretToken.Any(character => character is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or
                                                            >= '0' and <= '9' or '_' or '-')))
        {
            errors.Add("Webhook secret token must contain 1–256 characters from A–Z, a–z, 0–9, underscore or hyphen.");
        }

        if (_maxConnections is < 1 or > 100)
        {
            errors.Add("Webhook maximum connections must be between 1 and 100.");
        }
    }

    private bool TrySetListenerPrefix()
    {
        // HttpListener accepts wildcard hosts, but System.Uri requires a concrete host.
        var wildcard = ListenUrl.StartsWith("http://*:", StringComparison.OrdinalIgnoreCase) ||
                       ListenUrl.StartsWith("http://+:", StringComparison.OrdinalIgnoreCase);
        var url = wildcard ? "http://localhost:" + ListenUrl["http://*:".Length..] : ListenUrl;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttp ||
            address.PathAndQuery != "/" || address.Fragment.Length != 0 || address.UserInfo.Length != 0 ||
            address.Port == 0 || (wildcard && address.Host != "localhost"))
        {
            return false;
        }

        ListenerPrefix = wildcard ? $"http://{ListenUrl["http://".Length]}:{address.Port}/" : address.AbsoluteUri;
        return true;
    }

    private static bool IsJsonContentType(string contentType)
    {
        return MediaTypeHeaderValue.TryParse(contentType, out var type) &&
               string.Equals(type.MediaType, "application/json", StringComparison.OrdinalIgnoreCase);
    }

    internal bool IsValidSecret(string secretToken)
    {
        return secretToken is { Length: > 0 and <= MaxSecretLength } &&
               CryptographicOperations.FixedTimeEquals(_secretBytes, Encoding.UTF8.GetBytes(secretToken));
    }

    internal async Task Start(MessageClient client, CancellationToken cancellationToken)
    {
        if (ListenUrl != null)
        {
            _listener = new WebhookHttpListener(this, client);
        }

        try
        {
            var certificate = _certificateFactory?.Invoke();
            using (certificate?.Content)
            {
                await client.TelegramClient.SetWebhook(_url, certificate: certificate, maxConnections: _maxConnections,
                                                       allowedUpdates: client.AllowedUpdates,
                                                       dropPendingUpdates: client.DropPendingUpdates,
                                                       secretToken: _secretToken, cancellationToken: cancellationToken);
            }
        }
        catch
        {
            _listener?.Close();
            _listener = null;
            throw;
        }

        lock (_devices)
        {
            _acceptingUpdates = true;
        }

        _listener?.Receive();
    }

    internal async Task Drain()
    {
        if (_listener != null)
        {
            await _listener.StopAsync();
            _listener = null;
        }

        await DrainDevices();
    }

    private Task DrainDevices()
    {
        lock (_devices)
        {
            _acceptingUpdates = false;
            if (_devices.Count == 0)
            {
                return Task.CompletedTask;
            }

            _drained = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            return _drained.Task;
        }
    }

    internal Task DeleteIfConfigured(MessageClient client)
    {
        return _deleteOnStop ? client.TelegramClient.DeleteWebhook() : Task.CompletedTask;
    }

    internal async Task<HttpStatusCode> HandleRequestAsync(MessageClient client, string secretToken, Stream body,
                                                           string contentType, CancellationToken cancellationToken,
                                                           bool drainOnShutdown = false)
    {
        if (!IsValidSecret(secretToken))
        {
            return HttpStatusCode.Unauthorized;
        }

        if (!IsJsonContentType(contentType))
        {
            return HttpStatusCode.UnsupportedMediaType;
        }

        Update update;
        try
        {
            var read = JsonSerializer.DeserializeAsync<Update>(body, JsonBotAPI.Options, cancellationToken);
            // HttpListener can leave a socket read pending after cancellation. The listener aborts it on shutdown.
            update = _listener == null ? await read : await read.AsTask().WaitAsync(cancellationToken);
        }
        catch (JsonException)
        {
            return HttpStatusCode.BadRequest;
        }

        if (update is not { Id: > 0 })
        {
            return HttpStatusCode.BadRequest;
        }

        // Listener shutdown cancels incomplete reads. Once parsed, queued updates must finish before closing.
        var dispatchToken = drainOnShutdown ? CancellationToken.None : cancellationToken;
        try
        {
            return await TryHandleUpdateAsync(client, update, dispatchToken)
                ? HttpStatusCode.OK
                : HttpStatusCode.ServiceUnavailable;
        }
        catch (OperationCanceledException) when (dispatchToken.IsCancellationRequested)
        {
            throw;
        }
        catch (ApiRequestException error) when (error.ErrorCode is 429 or >= 500)
        {
            return HttpStatusCode.ServiceUnavailable;
        }
        catch (Exception)
        {
            return HttpStatusCode.InternalServerError;
        }
    }

    internal async Task HandleUpdateAsync(MessageClient client, Update update, CancellationToken cancellationToken)
    {
        if (!await TryHandleUpdateAsync(client, update, cancellationToken))
        {
            throw new InvalidOperationException("The bot is not receiving webhook updates.");
        }
    }

    private async Task<bool> TryHandleUpdateAsync(MessageClient client, Update update,
                                                  CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = new UpdateResult(update, null);
        var deviceId = result.DeviceId;
        var updateId = update.Id;
        DeviceUpdates device;
        lock (_devices)
        {
            if (!_acceptingUpdates)
            {
                return false;
            }

            if (!_devices.TryGetValue(deviceId, out device))
            {
                device = new DeviceUpdates();
                _devices.Add(deviceId, device);
            }

            device.Pending++;
        }

        try
        {
            await device.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Check after acquiring the device gate so concurrent retries see the first outcome.
                lock (_devices)
                {
                    if (updateId > 0 && _completedUpdates.Contains(updateId))
                    {
                        return true;
                    }
                }

                try
                {
                    await client.OnMessageLoop(result);
                }
                catch (ApiRequestException error) when (error.ErrorCode is 400 or 403)
                {
                    // Bot.Exception already reported the permanent rejection. Redelivery cannot repair it.
                }

                lock (_devices)
                {
                    if (updateId > 0 && _completedUpdates.Add(updateId))
                    {
                        _completionOrder.Enqueue(updateId);
                        if (_completionOrder.Count > RecentUpdateLimit)
                        {
                            _completedUpdates.Remove(_completionOrder.Dequeue());
                        }
                    }
                }
            }
            finally
            {
                device.Gate.Release();
            }
        }
        finally
        {
            lock (_devices)
            {
                if (--device.Pending == 0)
                {
                    _devices.Remove(deviceId);
                    device.Gate.Dispose();
                }

                if (_devices.Count == 0 && _drained != null)
                {
                    _drained.SetResult(true);
                    _drained = null;
                }
            }
        }

        return true;
    }

    private sealed class DeviceUpdates
    {
        public readonly SemaphoreSlim Gate = new(1, 1);

        public int Pending;
    }
}
