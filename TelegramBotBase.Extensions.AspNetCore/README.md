# TelegramBotBase.Extensions.AspNetCore

Run a TelegramBotBase bot alongside your ASP.NET Core app on .NET 10. Register one bot with `AddTelegramBot` before building the app. The extension registers `BotBase` as a singleton and starts and stops it with the host. It selects polling or webhook delivery from the bot configuration.

```sh
dotnet add package TelegramBotBase.Extensions.AspNetCore
```

## Webhooks behind Nginx

This example uses an existing ASP.NET Core server on port 9000. Set `Telegram__ApiKey` and `Telegram__WebhookSecret` in the environment. Generate a separate secret with `openssl rand -hex 32`. Replace the public hostname and use your own `StartForm`.

```csharp
using TelegramBotBase.Builder;
using TelegramBotBase.Extensions.AspNetCore;

const string WebhookUrl = "https://bot.example.com/bot/webhook";
const string ListenUrl = "http://127.0.0.1:9000";
const string ApiKeySetting = "Telegram:ApiKey";
const string WebhookSecretSetting = "Telegram:WebhookSecret";
const string HealthPath = "/health";

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(ListenUrl);

var bot = BotBaseBuilder.Create(builder.Configuration[ApiKeySetting]!)
    .WithStartForm<StartForm>()
    .WithWebhook(WebhookUrl, builder.Configuration[WebhookSecretSetting]!)
    .Build();

builder.Services.AddTelegramBot(bot);

var app = builder.Build();
app.MapGet(HealthPath, () => "ready");
await app.RunAsync();
```

In the HTTPS server block for `bot.example.com`, forward the request to the app. With no URI on `proxy_pass`, Nginx preserves the path and forwards the secret header by default.

```nginx
location = /bot/webhook {
    proxy_pass http://127.0.0.1:9000;
}
```

The extension uses the app's existing server and derives the POST path from the public URL. The app controls the local port. There is no need to specify `listenUrl`, map a route, register a handler or call `bot.Start()`. If the proxy rewrites the path to `/internal/hook`, use `builder.Services.AddTelegramBot(bot, path: "/internal/hook")` instead.

The extension handles matching POSTs before the app's middleware. It verifies the Telegram secret header before reading the JSON. Application authentication, rate limiting and request logging middleware do not run for these POSTs. Configure any required rate limits or access logging at the reverse proxy. Other paths and methods continue through the app. To verify the setup, send the bot `/start` and check its response. A POST without the secret should return HTTP 401.

### Delivery and shutdown

The extension passes the request to `BotBase.HandleWebhookAsync`. Core validates the secret and content type, parses the update and waits for the message loop before returning HTTP 200. Requests received while the bot is unavailable return HTTP 503. On shutdown, `bot.Stop()` waits for admitted updates before saving sessions. To remove the webhook on shutdown, pass `deleteOnStop: true` to `WithWebhook`.

## Polling and dependency injection

For polling, omit `WithWebhook`. Use the factory overload when forms need services from the app. Here `StartForm` can receive a scoped `OrderService` through its constructor.

```csharp
builder.Services.AddScoped<OrderService>();
builder.Services.AddTelegramBot(services => BotBaseBuilder.Create(apiKey)
    .WithServiceProvider<StartForm>(services)
    .DefaultCommands()
    .Build(),
    beforeStart: bot => bot.UploadBotCommands(),
    beforeStop: bot => bot.SentToAll("Bot will shut down now."));
```

Both callbacks are optional. The host awaits `beforeStart` before starting the bot and `beforeStop` before calling `bot.Stop()`. Inject `BotBase` into a controller, Razor Page or service to use the registered instance.

For a standalone console bot, use the core package's `WithWebhook` and `await bot.Start()` to run the built-in HTTP listener.
