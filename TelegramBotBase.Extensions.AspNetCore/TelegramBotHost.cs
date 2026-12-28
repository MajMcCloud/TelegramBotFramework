using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using TelegramBotBase.Base;

namespace TelegramBotBase.Extensions.AspNetCore;

internal sealed class TelegramBotHost : IHostedLifecycleService, IStartupFilter
{
    private readonly BotBase _bot;
    private readonly PathString _path;
    private readonly Func<BotBase, Task>? _beforeStart;
    private readonly Func<BotBase, Task>? _beforeStop;

    internal TelegramBotHost(BotBase bot, string? path,
                             Func<BotBase, Task>? beforeStart, Func<BotBase, Task>? beforeStop)
    {
        _bot = bot;
        _beforeStart = beforeStart;
        _beforeStop = beforeStop;
        if (path != null && (path.Length == 0 || path[0] != '/' || path.Contains('?') || path.Contains('#')))
        {
            throw new ArgumentException("The local webhook path must start with / and exclude the query and fragment.", nameof(path));
        }

        if (path != null && bot.WebhookPath == null)
        {
            throw new ArgumentException("A local webhook path requires webhook mode.", nameof(path));
        }

        _path = PathString.FromUriComponent(path ?? bot.WebhookPath ?? string.Empty);
    }

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            if (_path.HasValue)
            {
                app.Use(async (context, proceed) =>
                {
                    if (!HttpMethods.IsPost(context.Request.Method) || context.Request.Path != _path)
                    {
                        await proceed(context);
                        return;
                    }

                    await HandleWebhookAsync(context);
                });
            }

            next(app);
        };
    }

    private async Task HandleWebhookAsync(HttpContext context)
    {
        var request = context.Request;
        var secrets = request.Headers[WebhookReceiver.SecretHeader];
        var secret = secrets.Count == 1 ? secrets[0] : null;
        var status = await _bot.HandleWebhookAsync(secret, request.Body, request.ContentType, context.RequestAborted);
        context.Response.StatusCode = (int)status;
    }

    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        if (_beforeStart != null)
        {
            await _beforeStart(_bot);
        }

        await _bot.StartAsync(cancellationToken, useEmbeddedListener: false);
    }

    public async Task StoppingAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_beforeStop != null)
            {
                await _beforeStop(_bot);
            }
        }
        finally
        {
            await _bot.Stop();
        }
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
