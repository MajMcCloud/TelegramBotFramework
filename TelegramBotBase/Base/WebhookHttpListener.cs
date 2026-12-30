using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace TelegramBotBase.Base;

internal sealed class WebhookHttpListener
{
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
            _listener.Prefixes.Add(receiver.ListenerPrefix);
            if (receiver.PublicHostPrefix != null)
            {
                // Unix HttpListener resolves the prefix hostname when binding the socket.
                var host = new Uri(receiver.PublicHostPrefix).DnsSafeHost;
                if (!OperatingSystem.IsWindows() &&
                    !receiver.LocalAddress.Equals(Dns.GetHostAddresses(host).FirstOrDefault()))
                {
                    throw new InvalidOperationException("The public webhook hostname must resolve to the loopback listener address.");
                }

                _listener.Prefixes.Add(receiver.PublicHostPrefix);
            }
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
        if (_receiver.LocalAddress != null && !_receiver.LocalAddress.Equals(request.LocalEndPoint?.Address))
        {
            return HttpStatusCode.NotFound;
        }

        if (request.Url?.AbsolutePath != _receiver.Path)
        {
            return HttpStatusCode.NotFound;
        }

        if (request.HttpMethod != "POST")
        {
            return HttpStatusCode.MethodNotAllowed;
        }

        var secrets = request.Headers.GetValues(WebhookReceiver.SecretHeader);
        var secret = secrets is { Length: 1 } ? secrets[0] : null;
        return await _receiver.HandleRequestAsync(_client, secret, request.InputStream, request.ContentType,
                                                  _shutdown.Token, drainOnShutdown: true);
    }
}
