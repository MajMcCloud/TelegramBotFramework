using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace TelegramBotBase.Base;

internal sealed class WebhookHttpListener
{
    private const string SecretHeader = "X-Telegram-Bot-Api-Secret-Token";
    private const int WorkerCount = 4;
    private readonly HttpListener _listener = new();
    private readonly WebhookReceiver _receiver;
    private readonly MessageClient _client;
    private readonly CancellationTokenSource _shutdown = new();
    private Task _workers;

    internal WebhookHttpListener(WebhookReceiver receiver, MessageClient client)
    {
        _receiver = receiver;
        _client = client;
        try
        {
            _listener.Prefixes.Add(new Uri(receiver.ListenUrl).AbsoluteUri);
            _listener.Start();
        }
        catch
        {
            Close();
            throw;
        }
    }

    internal void Receive()
    {
        _workers = Task.WhenAll(Enumerable.Range(0, WorkerCount).Select(_ => ReceiveAsync()));
    }

    internal async Task StopAsync()
    {
        _shutdown.Cancel();
        try
        {
            await _workers;
        }
        finally
        {
            Close();
        }
    }

    internal void Close()
    {
        _listener.Close();
        _shutdown.Dispose();
    }

    private async Task ReceiveAsync()
    {
        while (!_shutdown.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync().WaitAsync(_shutdown.Token);
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                return;
            }

            try
            {
                var status = await HandleAsync(context.Request);
                context.Response.StatusCode = (int)status;
                context.Response.ContentLength64 = 0;
                context.Response.Close();
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                context.Response.Abort();
                return;
            }
            catch (Exception error) when (error is IOException or HttpListenerException or ObjectDisposedException)
            {
                context.Response.Abort();
            }
            catch (Exception error)
            {
                context.Response.Abort();
                await _client.OnReceiveError(new ErrorResult(error));
            }
        }
    }

    private async Task<HttpStatusCode> HandleAsync(HttpListenerRequest request)
    {
        if (request.Url?.AbsolutePath != _receiver.Path)
        {
            return HttpStatusCode.NotFound;
        }

        if (request.HttpMethod != "POST")
        {
            return HttpStatusCode.MethodNotAllowed;
        }

        var secrets = request.Headers.GetValues(SecretHeader);
        if (secrets is not { Length: 1 } || !_receiver.IsValidSecret(secrets[0]))
        {
            return HttpStatusCode.Unauthorized;
        }

        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type) ||
            !string.Equals(type.MediaType, "application/json", StringComparison.OrdinalIgnoreCase))
        {
            return HttpStatusCode.UnsupportedMediaType;
        }

        // HttpListener can leave a socket read pending after cancellation. Abort the response on shutdown.
        var read = WebhookReceiver.ReadUpdateAsync(request.InputStream, _shutdown.Token);
        var update = await read.WaitAsync(_shutdown.Token);
        return await _receiver.DispatchAsync(_client, update, _shutdown.Token);
    }
}
