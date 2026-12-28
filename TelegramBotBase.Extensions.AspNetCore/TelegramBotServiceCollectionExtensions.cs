using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace TelegramBotBase.Extensions.AspNetCore;

public static class TelegramBotServiceCollectionExtensions
{
    /// <summary>
    ///     Registers a bot for injection and manages its lifetime with the host.
    ///     Webhook bots receive POST requests on the public URL path unless a local path is specified.
    /// </summary>
    public static IServiceCollection AddTelegramBot(this IServiceCollection services, BotBase bot,
                                                    string? path = null, Func<BotBase, Task>? beforeStart = null,
                                                    Func<BotBase, Task>? beforeStop = null)
    {
        ArgumentNullException.ThrowIfNull(bot);
        return services.AddTelegramBot(_ => bot, path, beforeStart, beforeStop);
    }

    /// <summary>
    ///     Builds the bot with the application's service provider for dependency injection into forms.
    /// </summary>
    public static IServiceCollection AddTelegramBot(this IServiceCollection services, Func<IServiceProvider, BotBase> factory,
                                                    string? path = null, Func<BotBase, Task>? beforeStart = null,
                                                    Func<BotBase, Task>? beforeStop = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factory);
        if (services.Any(service => service.ServiceType == typeof(BotBase)))
        {
            throw new InvalidOperationException("The application already has a registered Telegram bot.");
        }

        services.AddSingleton(factory);
        services.AddSingleton(provider => new TelegramBotHost(provider.GetRequiredService<BotBase>(),
            provider.GetRequiredService<ILogger<TelegramWebhook>>(),
            path, beforeStart, beforeStop));
        services.AddSingleton<IHostedService>(provider => provider.GetRequiredService<TelegramBotHost>());
        services.AddSingleton<IStartupFilter>(provider => provider.GetRequiredService<TelegramBotHost>());
        return services;
    }
}
