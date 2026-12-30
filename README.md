
<p align="center">

<img src=".github/images/logo.png?raw=true" alt="TelegramBotBase" width="200" />

</p>


# .NET Telegram Bot Framework - Context based addon

![TelegramBotBase – A .NET framework for stateful Telegram bots](.github/images/banner-telegrambotbase.png?raw=true)

[![NuGet version (TelegramBotBase)](https://img.shields.io/nuget/vpre/TelegramBotBase.svg?style=flat-square)](https://www.nuget.org/packages/TelegramBotBase/)
[![Telegram chat](https://img.shields.io/badge/Support_Chat-Telegram-blue.svg?style=flat-square)](https://www.t.me/tgbotbase)

[![License](https://img.shields.io/github/license/MajMcCloud/telegrambotframework.svg?style=flat-square&maxAge=2592000&label=License)](https://raw.githubusercontent.com/MajMcCloud/TelegramBotFramework/master/LICENCE.md)
[![Package Downloads](https://img.shields.io/nuget/dt/TelegramBotBase.svg?style=flat-square&label=Package%20Downloads)](https://www.nuget.org/packages/TelegramBotBase)

**Showcase: [@TGBaseBot](https://t.me/TGBaseBot)**

**Support group: [@tgbotbase](https://t.me/tgbotbase)**

**Discord Server: [https://discord.gg/V3PxreDYfE](https://discord.gg/V3PxreDYfE)**

**Releases: [GitHub](https://github.com/MajMcCloud/TelegramBotFramework/releases)**

**Need your own bot? Get in touch https://t.me/botbasebuilder**

**on X: @florian_zevedei**

## Donate

Paypal: [https://paypal.me/majmccloud](https://paypal.me/majmccloud)

Bitcoin: `1GoUJYMwAvBipQTfw2FKydAz12J8RDyeJs` / `bc1qqwlp0p5ley29lsu6jhe0qv7s7963kfc7d0m53d`

Etherium: `0xAf3835104c2C3E5b3e721FA2c7365955e87DB931`

Litecoin: `LRhF1eB7kneFontcDRDU8YjJhEm2GoYHch`

Dashcoin: `XudiUwWtSmAJj1QDdVW7jocQumJFLsyoGZ`

Tron: `TYVZSykaVT1nKZnz9hjDgBRNB9VavU1bpW`

BitTorrent: `TYVZSykaVT1nKZnz9hjDgBRNB9VavU1bpW`

---

## Index

- [Quick start](#quick-start)
- [From message to reply](#from-message-to-reply)
- [Builder](#builder)
  * [Defaults](#defaults)
  * [Validation](#validation)
  * [Migrating from the stage builder](#migrating-from-the-stage-builder)
- [Features](#features)
  * [System calls & bot commands](#system-calls--bot-commands)
  * [FormBase lifecycle](#formbase-lifecycle)
  * [FormBase events and overrides](#formbase-events-and-overrides)
  * [Text messages handling](#text-messages)
  * [Buttons](#buttons)
  * [Custom controls](#custom-controls)
  * [Forms advanced](#forms-advanced)
- [Message Loops](#message-loops)
- [Special Forms](#special-forms)
  * [AlertDialog](#alert-dialog)
  * [AutoCleanForm](#autocleanform)
  * [PromptDialog](#prompt-dialog)
  * [ConfirmDialog](#confirm-dialog)
- [Controls](#controls)
  * [Label](#label)
  * [ProgressBar](#progress-bar)
  * [CalendarPicker](#calendar-picker)
  * [MonthPicker](#month-picker)
  * [TreeView](#tree-view)
  * [ToggleButton](#toggle-button)
  * [ButtonGrid](#button-grid)
    * [Paging and Searching](#paging--searching)
  * [TaggedButtonGrid](#tagged-button-grid)
  * [CheckedButtonList](#checked-button-list)
  * [MultiToggleButton](#multi-toggle-button)
- [Localizations](#localizations)
- [Groups](#groups)
  * [SplitterForm](#splitter-form)
  * [GroupForm](#group-form)
- [State Machine and Session Serialization (v3.0.0)](#statemachine-and-sessions)
  * [StateMachines](#statemachines)
    * [JSONStateMachine](#jsonstatemachine)
    * [XMLStateMachine](#xmlstatemachine)
  * [Interfaces](#interfaces)
    * [IStateMachine](#istatemachine)
    * [IStateForm](#istateform)
  * [Attributes](#attributes)
    * [SaveState](#savestate)
    * [IgnoreState](#ignorestate)
- [Session Lifetime and Limits](#session-lifetime-and-limits)
  * [Ending sessions](#ending-sessions)
  * [Session limits](#session-limits)
  * [Opting out of eviction](#opting-out-of-eviction)
  * [Session limits and state machines](#session-limits-and-state-machines)
  * [Forms holding other forms](#forms-holding-other-forms)
- [Navigation and NavigationController (v4.0.0)](#navigation-and-navigationcontroller)
  * [As of Now](#as-of-now)
  * [Usage](#usage)
- [Threading & Performance](#threading--performance)
- [Request Dispatcher](#request-dispatcher)
  * [RequestDispatcherSettings](#requestdispatchersettings)
  * [DefaultRequestDispatcher](#defaultrequestdispatcher)
  * [FullRequestDispatcher](#fullrequestdispatcher)
  * [Direct Dispatcher](#direct-dispatcher)
  * [Request Priority](#request-priority)
  * [Calling Telegram API Methods](#calling-telegram-api-methods)
  * [Creating a Custom Dispatcher](#creating-a-custom-dispatcher)
- [Action Manager (Extension)](#action-manager)
- [Extensions](#extensions)
  * [TelegramBotBase.Extensions.Images](#telegrambotbaseextensionsimages)
  * [TelegramBotBase.Extensions.Images.IronSoftware](#telegrambotbaseextensionsimagesironsoftware)
  * [TelegramBotBase.Extensions.Serializer.Database.MSSQL](#telegrambotbaseextensionsserializerdatabasemssql)
  * [TelegramBotBase.Extensions.Serializer.Database.PostgreSql](#telegrambotbaseextensionsserializerdatabasepostgresql)
  * [TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson](#telegrambotbaseextensionsserializerlegacynewtonsoftjson)
  * [TelegramBotBase.Extensions.ActionManager](#telegrambotbaseextensionsactionmanager)
- [Test Project](#test-project)
- [Examples](#examples)

---

## Quick start

Each chat has an active form that determines how the bot interprets a message. For example, “Paris” can be a city to look up in one chat and the answer to a quiz in another.

![WeatherForm replies to Paris with the temperature. QuizForm replies to the same message with Correct!](.github/images/concepts/overview.svg)

TelegramBotBase and its extensions target .NET 10. Use the .NET 10 SDK to build
the framework, examples, and tests from source.

First of all, create a new empty dotnet console project and paste some code:

```csharp
// public async Task Main(string[] args)

var bot = BotBaseBuilder.Create("{YOUR API KEY}") // do not store your API key as plain text in project sources
    .WithStartForm<StartForm>()
    .Build();

// Upload bot commands (by default only /start) to BotFather
await bot.UploadBotCommands();

// Start your Bot
await bot.Start();
```

> **Note:**  
> Never store your API key as plain text in your project sources. Prefer secure alternatives like
> [User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), environment variables or an
> `appsettings.json` that is excluded from source control.

> **Note:**  
> `UploadBotCommands()` only needs to be called when your bot commands actually change. It is not required on every
> startup, so you can skip it once your commands are registered with BotFather.

The `BotBase` class will manage a lot of things for you, like bot commands, action events and so on.
`StartForm` is your first form which every user will get internally redirected to, *just like a start page*.
It needs to be a subclass of `FormBase` you will find in namespace `TelegramBotBase.Form`

Subscribe to [form lifecycle events](#formbase-lifecycle) in the constructor. Override message handlers such as `Load` to respond to updates in the current chat via `Device`.

```csharp
public class Start : FormBase
{
     
    public Start()
    {
        //Additional event handlers
        Init += Start_Init;
        Opened += Start_Opened;
        Closed += Start_Closed;
    }

    // Read navigation arguments from e.Args before Opened runs.
    private async Task Start_Init(object sender, TelegramBotBase.Args.InitEventArgs e)
    {
    }

    // Show an initial prompt when the form opens.
    private async Task Start_Opened(object sender, EventArgs e)
    {
    }

    // Release resources while Device is still available.
    private async Task Start_Closed(object sender, EventArgs e)
    {
    }

    // The default message loop calls PreLoad before LoadControls and Load.
    public override async Task PreLoad(MessageResult message)
    {
    }

    // Gets invoked on every Message/Action/Data in this context
    public override async Task Load(MessageResult message)
    {
        // `Device` is a wrapper for current chat - you can easily respond to the user
        await this.Device.Send("Hello world!");
    }

    // Gets invoked on edited messages
    public override async Task Edited(MessageResult message)
    {
    }

    // Gets invoked on Button clicks
    public override async Task Action(MessageResult message)
    {
    }

    // Gets invoked on Data uploades by the user (of type Photo, Audio, Video, Contact, Location, Document)
    public override async Task SentData(DataResult data)
    {
    }

    //Gets invoked on every Message/Action/Data to render Design or Response 
    public override async Task Render(MessageResult message)
    {
    }
}
```

Send a message after loading a specific form:

```csharp
await this.Device.Send("Hello world!");
```

Want to go to a different form?
Go ahead, create it, initialize it and navigate to it:

```csharp
var form = new TestForm();
await this.NavigateTo(form);
```

## From message to reply

In the [registration example](#forms-advanced), the user replies `Ada`. The default `FormBaseMessageLoop` calls `Load` on the active form, which stores the first name. `Render` then asks for the last name.

![The bot acquires the session and loads its active form. If the form changes during loading, the same update runs on the new form up to the navigation limit. Otherwise the current form renders its reply.](.github/images/concepts/message-flow.svg)

The purple branch shows what happens if `Load` calls `NavigateTo` instead. The old form skips rendering. The bot runs the [message loop](#message-loops) again with the same update on the new form, without waiting for another message. `NavigationMaximum` limits the total number of passes per update to 10 by default.

## Builder

`BotBaseBuilder.Create(apiKey)` returns an `IBotBaseBuilder` from the `TelegramBotBase.Builder` namespace.
The API key and a start form or form factory are required. Every other setting is optional. Configuration methods
return the same `IBotBaseBuilder`, so they can be chained in any order. If a setting is configured twice, the
last call wins. `Build()` validates the configuration and returns a `BotBase`.

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .ConfigureNetworking(n =>
    {
        n.UseProxy("http://127.0.0.1:8080");
        n.Timeout = TimeSpan.FromSeconds(30);
        n.DropPendingUpdates = true;
    })
    .DefaultCommands()
    .UseJSON(AppContext.BaseDirectory + "config\\states.json")
    .UseGerman()
    .UseThreadPool()
    .WithDefaultSessionLimits()
    .Build();
```

The builder can also be used step by step, like the ASP.NET Core builders:

```csharp
IBotBaseBuilder builder = BotBaseBuilder.Create("{YOUR API KEY}");
builder.WithStartForm<StartForm>();

if (useThreadPool)
{
    builder.UseThreadPool();
}

var bot = builder.Build();
```

A builder creates exactly one bot, a second `Build()` call throws an `InvalidOperationException`.

### Defaults

| Setting            | Default                                                | Methods                                                                                                                                                 |
|--------------------|--------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------|
| Start form         | required                                               | `WithStartForm<T>()`, `WithStartForm(type)`, `WithServiceProvider<T>(serviceProvider)`, `WithServiceProvider(type, serviceProvider)`, `WithFormFactory(factory)` |
| Message loop       | `FormBaseMessageLoop`                                  | `DefaultMessageLoop(externalActionManager)`, `MinimalMessageLoop()`, `FullMessageLoop()`, `MiddlewareMessageLoop(...)`, `CustomMessageLoop(...)`         |
| Networking         | direct connection, 60 seconds timeout, pending updates are kept | `ConfigureNetworking(n => ...)` with `UseProxy(address)`, `UseProxy(host, port)`, `UseHttpClient(...)`, `UseBotClient(...)`, `Timeout`, `DropPendingUpdates` |
| Request dispatcher | `DefaultRequestDispatcher` with default settings       | `UseDefaultRequestDispatcher(settings)`, `UseFullRequestDispatcher()`, `UseDirectDispatcher()`, `UseCustomRequestDispatcher(...)`                        |
| Bot commands       | only `/start` ("Starts the bot")                       | `DefaultCommands()` (`/start`, `/help`, `/settings`), `CustomCommands(...)` (starts from an empty list), `NoCommands()`                                  |
| Serialization      | none, sessions are not saved                           | `UseJSON()`, `UseXML()`, `UseSerialization(stateMachine)`, extension packages (i.e. `UseSqlDatabase(...)`)                                               |
| Language           | the current `Default.Language`, which is English by default | `UseEnglish()`, `UseGerman()`, `UsePersian()`, `UseRussian()`, `UseUkrainian()`, `UseBelarusian()`, `UseLanguage(localization)`                     |
| Update receiving   | polling, one update at a time                          | `UseThreadPool()`, `UseThreadPool(workerThreads, ioThreads)`, `WithWebhook(url, secretToken, ...)`                                                       |
| Session limits     | none, sessions are kept in memory until they end       | `WithDefaultSessionLimits()`, `WithSessionLimits(...)`                                                                                                  |

The language is applied to `Default.Language` when `Build()` is called.

### Receiving updates by webhook

Set `Telegram__ApiKey` and `Telegram__WebhookSecret` in the environment. Use a separate webhook secret for the public HTTPS URL. `Start()` opens a local HTTP listener, registers the public URL with Telegram and handles incoming updates automatically.

```csharp
const string WebhookUrl = "https://bot.example.com/bot/webhook";
const string ListenUrl = "http://127.0.0.1:9000";
const string ApiKeySetting = "Telegram__ApiKey";
const string WebhookSecretSetting = "Telegram__WebhookSecret";

var bot = BotBaseBuilder.Create(Environment.GetEnvironmentVariable(ApiKeySetting)!)
    .WithStartForm<StartForm>()
    .WithWebhook(WebhookUrl, Environment.GetEnvironmentVariable(WebhookSecretSetting)!,
                 listenUrl: ListenUrl)
    .Build();

await bot.Start();
```

`listenUrl` defaults to `http://127.0.0.1:8080`. The built-in listener checks Telegram's secret header, reads the JSON and dispatches the update before responding.

For ASP.NET Core, use [TelegramBotBase.Extensions.AspNetCore](TelegramBotBase.Extensions.AspNetCore/README.md). `builder.Services.AddTelegramBot(bot)` manages the bot lifecycle and uses the app's server for webhooks.

For a custom HTTP host, pass `listenUrl: null`. Require exactly one `X-Telegram-Bot-Api-Secret-Token` header and return the status from `await bot.HandleWebhookAsync(secret, requestBody)`.

To receive channel posts and edits, use `FullMessageLoop()` or a custom loop that requests `ChannelPost` and `EditedChannelPost`. The default loop excludes these types from `allowed_updates`. Both use the channel chat ID for the session.

A running bot remembers the last 4,096 completed webhook update IDs in memory. Repeated deliveries of those IDs are acknowledged without dispatch. This history belongs to one bot instance and is lost when the process exits.

Handler errors raise `bot.Exception`. HTTP delivery returns 503 for Telegram API errors 429 and 5xx, and 500 for other handler failures. In webhook mode, the default and full request dispatchers propagate the final 429 after exhausting retries. Telegram API errors 400 and 403 are acknowledged to avoid retrying permanent rejections. For custom queues, `HandleUpdateAsync` propagates retryable and unexpected failures to the caller. A retry may repeat side effects that occurred before the failure.

`await bot.Stop()` closes the listener after parsed updates, including those waiting for their device, finish. Telegram keeps the webhook registered by default. To switch back to polling, configure `deleteOnStop: true` before starting the bot or call Telegram's `DeleteWebhook` before polling.

#### Nginx with a loopback listener

In the HTTPS server block, forward the public path to the address in `listenUrl`. Use `$proxy_host` so the Host header matches the listener's address and port. Forwarding the public hostname with `$host` can cause `HttpListener` to return 404 before the bot sees the update.

```nginx
location = /bot/webhook {
    proxy_pass http://127.0.0.1:9000;
    proxy_set_header Host $proxy_host;
}
```

Nginx forwards Telegram's secret header by default. Keep the path and port in sync with the example above.

Explicit wildcard prefixes such as `http://*:9000` and `http://+:9000` may bind every interface. Use them only on an isolated network with access restricted to your proxy.

### Validation

`Build()` checks the whole configuration and throws a `BotBaseBuilderException` (an `InvalidOperationException`)
that lists every problem in its message and in `Errors`, for example:

```
The bot configuration is invalid:
 - Start form: No start form is configured. Call WithStartForm, WithServiceProvider or WithFormFactory.
 - Networking: the proxy address 'localhost' is not a valid absolute URI.
 - Session limits: The maximum number of sessions has to be at least 1.
```

`Create` throws an `ArgumentException` for an empty API key, and methods throw an `ArgumentNullException` for
`null` arguments.

### Migrating from the stage builder

The stage interfaces (`IAPIKeySelectionStage`, ..., `IBuildingStage`) and `QuickStart` were removed.
Configuration methods return `IBotBaseBuilder` and can be called in any order. Use the table to update existing calls.

| Before                                                                  | Now                                                                                    |
|-------------------------------------------------------------------------|----------------------------------------------------------------------------------------|
| `BotBaseBuilder.Create().WithAPIKey(key)`                               | `BotBaseBuilder.Create(key)`                                                           |
| `.QuickStart<T>(key)`                                                   | `BotBaseBuilder.Create(key).WithStartForm<T>()`                                        |
| `.QuickStart(key, type)`                                                | `BotBaseBuilder.Create(key).WithStartForm(type)`                                       |
| `.QuickStart(key, formFactory)`                                         | `BotBaseBuilder.Create(key).WithFormFactory(formFactory)`                              |
| `.QuickStart...(key, ..., true)`                                        | add `.ConfigureNetworking(n => n.DropPendingUpdates = true)`                           |
| `.DefaultMessageLoop()`                                                 | remove                                                                                 |
| `.DefaultMessageLoop(manager)`, `.FullMessageLoop(...)`, `.MinimalMessageLoop()`, `.MiddlewareMessageLoop(...)`, `.CustomMessageLoop(instance)` | unchanged                         |
| `.CustomMessageLoop<T>()`                                               | unchanged, `T` has to implement `IMessageLoopFactory` (checked by the compiler)       |
| `.WithStartForm(...)`, `.WithServiceProvider(...)`, `.WithFormFactory(...)` | unchanged, still required                                                          |
| `.NoProxy()`                                                            | remove                                                                                 |
| `.NoProxy(throwPendingUpdates, timeoutInSeconds)`                       | `.ConfigureNetworking(n => { n.DropPendingUpdates = throwPendingUpdates; n.Timeout = TimeSpan.FromSeconds(timeoutInSeconds); })` |
| `.WithProxy(address, throwPendingUpdates, timeoutInSeconds)`            | `.ConfigureNetworking(n => n.UseProxy(address))`, optionally with a `NetworkCredential`, plus `DropPendingUpdates` and `Timeout` as above |
| `.WithHostAndPort(host, port, throwPendingUpdates, timeoutInSeconds)`   | `.ConfigureNetworking(n => n.UseProxy(host, port))`, plus `DropPendingUpdates` and `Timeout` as above |
| `.WithHttpClient(client, throwPendingUpdates, timeoutInSeconds)`        | `.ConfigureNetworking(n => n.UseHttpClient(client))`, plus `DropPendingUpdates` and `Timeout` as above |
| `.WithBotClient(client, throwPendingUpdates, timeoutInSeconds)`         | `.ConfigureNetworking(n => n.UseBotClient(client))`, plus `DropPendingUpdates` and `Timeout` as above |
| `.UseDefaultRequestDispatcher()`                                        | remove                                                                                 |
| `.UseDefaultRequestDispatcher(settings)`                                | unchanged, `settings` must not be `null`                                               |
| `.UseFullRequestDispatcher(settings)`                                   | unchanged                                                                              |
| `.UseDirectDispatcher()`                                                | unchanged                                                                              |
| `.UseCustomRequestDispatcher(client => ...)`                            | unchanged, `client` is the final client of the bot                                     |
| `.UseCustomRequestDispatcher(dispatcher)`                               | unchanged                                                                              |
| `.OnlyStart()`                                                          | remove                                                                                 |
| `.NoCommands()`                                                         | `.NoCommands()` (needed, the default registers `/start`)                               |
| `.DefaultCommands()`                                                    | unchanged                                                                              |
| `.CustomCommands(a => ...)`                                             | unchanged, the list passed to the delegate is empty                                    |
| `.NoSerialization()`                                                    | remove                                                                                 |
| `.UseSerialization(...)`, `.UseJSON(...)`, `.UseXML(...)`                       | unchanged                                                                     |
| `.UseSimpleJSON(...)`                                                   | `.UseJSON(...)` with the same path and fallback form                           |
| `.UseSqlDatabase(...)`, `.UsePostgreSqlDatabase(...)`, `.UseNewtonsoftJson(...)` | same calls, now extend and return `IBotBaseBuilder`                           |
| `.DefaultLanguage()`                                                    | remove                                                                                 |
| `.UseEnglish()`, `.UseGerman()`, `.UsePersian()`, `.UseRussian()`, `.UseUkrainian()`, `.UseBelarusian()` | unchanged, the language is set in `Build()`           |
| `.Custom(localization)`                                                 | `.UseLanguage(localization)`                                                           |
| `.UseSingleThread()`                                                    | remove                                                                                 |
| `.UseThreadPool()`, `.UseThreadPool(workerThreads, ioThreads)`          | unchanged                                                                              |
| `.NoSessionLimits()`                                                    | remove                                                                                 |
| `.WithDefaultSessionLimits()`                                           | unchanged                                                                              |
| `.WithSessionLimits(limits)`, `.WithSessionLimits(l => ...)`            | unchanged, invalid limits are reported by `Build()`                                    |

Other changes to check:

- Use `IBotBaseBuilder` for variables and return types previously typed as a stage interface or `BotBaseBuilder`.
  Declare custom fluent extensions with a `this IBotBaseBuilder builder` parameter and an `IBotBaseBuilder` return type.
- `Default.Language` is set when `Build()` is called, not when `UseGerman()` and the other language methods are called.
- `null` arguments throw an `ArgumentNullException` right away, for example `CustomCommands(null)`,
  `UseSerialization(null)` and `WithStartForm((Type)null)`.
- Configuration errors are reported by `Build()` in a `BotBaseBuilderException` instead of being thrown by the call
  that caused them: an invalid proxy address, an invalid API key, invalid session limits.
- A builder creates one bot, a second `Build()` call throws an `InvalidOperationException`.
- The request dispatcher always uses the same `MessageClient` as the bot, also with `UseThreadPool()`.
- Replace `Device.Api(...)` with `Device.Dispatch(...)` and `Device.KickUser(...)` with `Device.BanUser(...)`.
- Configure retries with `RequestDispatcherSettings.MaxRetryAttempts` in place of `ESettings.MaxNumberOfRetries`
  and `DeviceSession.MaxNumberOfRetries`.
- Replace `Sessions.EndSession(...)` with `await Sessions.EndSessionAsync(...)`.
- Replace `SimpleJsonStateMachine` with `JsonStateMachine`. Existing SimpleJSON files retain their format.

## Features

### System calls & bot commands

Using BotFather you can add *Commands* to your bot. The user will see them as popups in a dialog.
Before starting (and later, for sure), you could add them to your BotBase.

The framework recognizes a Telegram bot command entity at the start of an incoming text message (`Update.Message`).
`MessageResult.IsBotCommand` identifies that case, and `MessageResult.BotCommand` gives the command name without the
`@bot_username` suffix. The `BotCommand` event is raised when that command is registered with the bot.

`hello /start` is handled as ordinary text. If a message contains `/start /help`, the framework considers only
`/start` for dispatch and passes `/help` as an argument.

Below we have 4 commands.

`/start` - opens the start form

`/form1` - navigates in this context to form1

`/form2` - navigates in this context to form2

`/params` - demonstrates the use of parameters per command (i.e. /params 1 2 3 test ...)

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<Start>()
    .CustomCommands(a =>
    {
        a.Start("Starts the bot");
        a.Add("form1","Opens test form 1");
        a.Add("form2", "Opens test form 2");
        a.Add("params", "Returns all send parameters as a message.");
    })
    .UseEnglish()
    .Build();

bot.BotCommand += async (s, en) =>
{
    switch (en.Command)
    {
        case "/form1":
            var form1 = new TestForm();
            await en.Device.ActiveForm.NavigateTo(form1);
            break;

        case "/form2":
            var form2 = new TestForm2();
            await en.Device.ActiveForm.NavigateTo(form2);
            break;

        case "/params":
            string m = en.Parameters.DefaultIfEmpty("").Aggregate((a, b) => a + " and " + b);
            await en.Device.Send("Your parameters are " + m, replyTo: en.Device.LastMessage);
            break;
    }
};

await bot.UploadBotCommands();

await bot.Start();
```

The default message loop checks for registered bot commands before calling the form. If the command handler sets `en.Handled = true`, the loop returns without passing the command to `Load`.

### FormBase lifecycle

Use `Opened` to greet the user when a form opens, `Load` to handle text replies, and `Action` for button callbacks that controls have not handled. A user can send several messages without opening the form again.

![Init and Opened prepare the form. Updates run through the message loop. NavigateTo closes and disposes the old form, while OpenModal keeps the parent alive for ReturnFromModal.](.github/images/concepts/form-lifecycle.svg)

Subscribe to the three asynchronous **events** with `+=` in the constructor, as in the [start form](#quick-start). The framework raises them through `OnInit`, `OnOpened` and `OnClosed`. Those methods are not virtual.

| Event | When to use it |
| --- | --- |
| `Init` | Read `e.Args` passed to `NavigateTo` or `OpenModal`, or attach controls to the device. |
| `Opened` | Show the initial view after `Init`. A restored form also receives `Init` and `Opened`, so avoid repeating one-time work such as creating an order. |
| `Closed` | Stop timers or release resources before `DisposeAsync` clears `Device` and `Client`. |

With `NavigateTo`, the outgoing form finishes `Closed` and disposal before the new form receives `Init` and `Opened`. The [message loop](#from-message-to-reply) can then process the same update on the new form. By contrast, [session eviction](#session-limits) disposes the form without raising `Closed`.

### FormBase events and overrides

Use `override` to change how [FormBase](TelegramBotBase/Base/FormBase.cs) processes an update, navigates or participates in session management. For example, when a user sends a photo, the default loop calls `Load` **and then** `SentData`. Handle the photo in `SentData` to avoid processing it twice.

![FormBase events and overrides grouped by lifecycle, update handling, navigation and session management. Controls receive callbacks before the form.](.github/images/concepts/form-base-api.svg)

**Update handling.** The [default loop](TelegramBotBase/MessageLoops/FormBaseMessageLoop.cs) checks registered commands first. A handled command skips the form for that pass. Otherwise, the loop calls the following methods in order, skipping rows whose conditions do not apply. Each takes a `MessageResult` except `SentData`, which takes a `DataResult`.

| Override | When it runs and what to do |
| --- | --- |
| `PreLoad` | Prepare the form before controls see the update. In an [AutoCleanForm](#autocleanform), call `await base.PreLoad(message)` to preserve automatic cleanup. |
| `LoadControls` | Pass the update to the addressed control, or to all enabled controls if no control matches. |
| `Load` | Read input or update shared state. This also runs for edits and callbacks, not just text. |
| `SentData` | Process a photo, video, audio file, document, contact or location on `UpdateType.Message`. |
| `Edited` | React to `UpdateType.EditedMessage`. The loop does not call this method for `EditedBusinessMessage`. |
| `ActionControls` | If the form has not switched and `message.IsAction` is true, give controls the first chance to handle an unhandled callback. |
| `Action` | Handle callbacks left over from `ActionControls`. Set `message.Handled = true` to stop further callback routing. |
| `RenderControls` | Render enabled controls if the loop reaches the render stage without switching forms. |
| `Render` | Show the form's reply after its controls have rendered. |

If you override `LoadControls`, `ActionControls` or `RenderControls`, call the corresponding `base` method to keep the default control behavior. Setting `Handled` in `Action` does not suppress rendering. [MinimalMessageLoop](#minimalmessageloop) calls only `Load`.

**Navigation and sessions.** These members are independent of the per-update sequence.

| Override | Purpose |
| --- | --- |
| `NavigateTo(FormBase newForm, params object[] args)` | Replace the current form. Call `base.NavigateTo(newForm, args)` to keep the standard close and open sequence. |
| `OpenModal(ModalDialog newForm, params object[] args)` | Open a dialog without closing the parent. The default implementation hides the parent's controls and passes `args` to the dialog's `Init` event. |
| `ReturnFromModal(ModalDialog modal)` | Read the dialog result on the parent after the dialog calls `CloseForm()`. The parent does not receive another `Opened` event. |
| `GetLinkedForms()` | Return other forms that should be disposed with the session. Include `base.GetLinkedForms()` to preserve existing links. See [Forms holding other forms](#forms-holding-other-forms). |
| `CanEvict` (property) | Return `false` to protect the session from [limit-based eviction](#session-limits) during a critical step. The default is `true`. |

### Text messages

Use `MessageResult.MessageText` to read the full text of an incoming message. `Command` remains an alias for `MessageText`.

<img src=".github/images/example1.PNG" />

```csharp
public class SimpleForm : AutoCleanForm
{
    public SimpleForm()
    {
        DeleteSide = EDeleteSide.Both;
        DeleteMode = EDeleteMode.OnLeavingForm;

        Opened += SimpleForm_Opened;
    }

    private async Task SimpleForm_Opened(object sender, EventArgs e)
    {
        await Device.Send("Hello world! (send 'back' to get back to Start)\r\nOr\r\nhi, hello, maybe, bye and ciao");
    }

    public override async Task Load(MessageResult message)
    {
        var messageId = message.MessageId;

        switch (message.MessageText)
        {
            case "hello":
            case "hi":
                // Send a simple message
                await this.Device.Send("Hello you there !");
                break;
    
            case "maybe":
                // Send a simple message and reply to the one of himself
                await this.Device.Send("Maybe what?", replyTo: messageId);
                break;
    
            case "bye":
            case "ciao":
                // Send a simple message
                await this.Device.Send("Ok, take care !");
                break;
        }
    }
}
```

### Buttons

<img src=".github/images/example2.PNG" />

```csharp
public class ButtonTestForm : AutoCleanForm
{
    public ButtonTestForm()
    {
        this.DeleteMode = EDeleteMode.OnLeavingForm;
        Opened += ButtonTestForm_Opened;
    }

    private async Task ButtonTestForm_Opened(object sender, EventArgs e)
    {
        await this.Device.Send("Hello world! (Click 'back' to get back to Start)");
    }

    public override async Task Action(MessageResult message)
    {
        var call = message.GetData<CallbackData>();
        await message.ConfirmAction();

        if (call == null)
            return;

        message.Handled = true;

        switch (call.Value)
        {
            case "button1":
                await this.Device.Send("Button 1 pressed");
                break;

            case "button2":
                await this.Device.Send("Button 2 pressed");
                break;

            case "button3":
                await this.Device.Send("Button 3 pressed");
                break;

            case "button4":
                await this.Device.Send("Button 4 pressed");
                break;

            case "back":
                var st = new Start();
                await this.NavigateTo(st);
                break;

            default:
                message.Handled = false;
                break;
        }
    }

    public override async Task Render(MessageResult message)
    {
        ButtonForm btn = new ButtonForm();

        btn.AddButtonRow(new ButtonBase("Button 1", new CallbackData("a", "button1").Serialize()), new ButtonBase("Button 2", new CallbackData("a", "button2").Serialize()));
        btn.AddButtonRow(new ButtonBase("Button 3", new CallbackData("a", "button3").Serialize()), new ButtonBase("Button 4", new CallbackData("a", "button4").Serialize()));
        btn.AddButtonRow(new ButtonBase("Google.com", "google", "https://www.google.com"), new ButtonBase("Telegram", "telegram", "https://telegram.org/"));
        btn.AddButtonRow(new ButtonBase("Back", new CallbackData("a", "back").Serialize()));

        await this.Device.Send("Click a button", btn);
    }
}
```

### Custom controls

There is a bunch of ready to use controls. For example, progress bar.

<img src=".github/images/example3.PNG" />

```csharp
public class ProgressTest : AutoCleanForm
{
    public ProgressTest()
    {
        this.DeleteMode = EDeleteMode.OnLeavingForm;
        Opened += ProgressTest_Opened;
        Closed += ProgressTest_Closed;
    }

    private async Task ProgressTest_Opened(object sender, EventArgs e)
    {
        await this.Device.Send("Welcome to ProgressTest");
    }

    public override async Task Action(MessageResult message)
    {
        var call = message.GetData<CallbackData>();
        await message.ConfirmAction();

        if (call == null) return;

        TelegramBotBase.Controls.ProgressBar Bar = null;

        switch (call.Value)
        {
            case "standard":
                Bar = new TelegramBotBase.Controls.ProgressBar(0, 100, TelegramBotBase.Controls.ProgressBar.eProgressStyle.standard);
                Bar.Device = this.Device;
                break;

            case "squares":
                Bar = new TelegramBotBase.Controls.ProgressBar(0, 100, TelegramBotBase.Controls.ProgressBar.eProgressStyle.squares);
                Bar.Device = this.Device;
                break;

            case "circles":
                Bar = new TelegramBotBase.Controls.ProgressBar(0, 100, TelegramBotBase.Controls.ProgressBar.eProgressStyle.circles);
                Bar.Device = this.Device;
                break;

            case "lines":
                Bar = new TelegramBotBase.Controls.ProgressBar(0, 100, TelegramBotBase.Controls.ProgressBar.eProgressStyle.lines);
                Bar.Device = this.Device;
                break;

            case "squaredlines":
                Bar = new TelegramBotBase.Controls.ProgressBar(0, 100, TelegramBotBase.Controls.ProgressBar.eProgressStyle.squaredLines);
                Bar.Device = this.Device;
                break;

            case "start":
                var sf = new Start();
                await sf.Init();
                await this.NavigateTo(sf);
                return;

            default:
                return;
        }

        // Render Progress bar and show some "example" progress
        await Bar.Render();

        this.Controls.Add(Bar);

        for (int i = 0; i <= 100; i++)
        {
            Bar.Value++;
            await Bar.Render();

            Thread.Sleep(250);
        }
    }

    public override async Task Render(MessageResult message)
    {
        ButtonForm btn = new ButtonForm();

        btn.AddButtonRow(new ButtonBase("Standard", new CallbackData("a", "standard").Serialize()), new ButtonBase("Squares", new CallbackData("a", "squares").Serialize()));
        btn.AddButtonRow(new ButtonBase("Circles", new CallbackData("a", "circles").Serialize()), new ButtonBase("Lines", new CallbackData("a", "lines").Serialize()));
        btn.AddButtonRow(new ButtonBase("Squared Line", new CallbackData("a", "squaredlines").Serialize()));
        btn.AddButtonRow(new ButtonBase("Back to start", new CallbackData("a", "start").Serialize()));

        await this.Device.Send("Choose your progress bar:", btn);
    }

    private async Task ProgressTest_Closed(object sender, EventArgs e)
    {
        // NavigateTo already cleans up the controls before raising Closed.
        await this.Device.Send("Ciao from ProgressTest");
    }
}
```

### Forms advanced

The same `PerForm` instance collects three replies. `Load` stores each answer in the first empty field. `Render` asks for the next field or displays a summary once all three fields are set. [Follow one reply through the message loop](#from-message-to-reply).

![PerForm saves Ada as the first name, Lovelace as the last name and ada@example.org as the email address.](.github/images/concepts/forms.svg)

<img src=".github/images/example4.1.PNG" />

<img src=".github/images/example4.2.PNG" />

<img src=".github/images/example4.3.PNG" />

<img src=".github/images/example4.4.PNG" />

```csharp
public class PerForm : AutoCleanForm
{
    public string EMail { get; set; }

    public string Firstname { get; set; }

    public string Lastname { get; set; }

    public async override Task Load(MessageResult message)
    {
        if (string.IsNullOrWhiteSpace(message.MessageText)) return;

        if (this.Firstname == null)
        {
            this.Firstname = message.MessageText;
            return;
        }

        if (this.Lastname == null)
        {
            this.Lastname = message.MessageText;
            return;
        }

        if (this.EMail == null)
        {
            this.EMail = message.MessageText;
            return;
        }
    }

    public async override Task Action(MessageResult message)
    {
        var call = message.GetData<CallbackData>();
        await message.ConfirmAction();

        if (call == null) return;

        switch (call.Value)
        {
            case "back":
                var start = new Start();
                await this.NavigateTo(start);
                break;
        }
    }

    public async override Task Render(MessageResult message)
    {
        if (this.Firstname == null)
        {
            await this.Device.Send("What’s your first name?");
            return;
        }

        if (this.Lastname == null)
        {
            await this.Device.Send("What’s your last name?");
            return;
        }

        if (this.EMail == null)
        {
            await this.Device.Send("What’s your email address?");
            return;
        }

        string s = "";

        s += "Firstname: " + this.Firstname + "\r\n";
        s += "Lastname: " + this.Lastname + "\r\n";
        s += "E-Mail: " + this.EMail + "\r\n";

        ButtonForm bf = new ButtonForm();
        bf.AddButtonRow(new ButtonBase("Back", new CallbackData("a", "back").Serialize()));

        await this.Device.Send("Your details:\r\n" + s, bf);
    }
}
```

[Another case](TelegramBotBase.Test/Tests/Register/PerStep.cs), where every of these 3 inputs gets requested by 
different forms. Just for
imagination of the possibilities.

## Message Loops

![For plain text without navigation, FormBaseMessageLoop calls PreLoad, LoadControls, Load, RenderControls and Render in order. MinimalMessageLoop calls only Load.](.github/images/concepts/message-loops.svg)

Message loops define how incoming updates and messages are processed by the bot. Depending on your requirements, you can choose from several implementations, each offering different levels of complexity and flexibility.

Select one with `DefaultMessageLoop(...)`, `MinimalMessageLoop()`, `MiddlewareMessageLoop(...)`, `FullMessageLoop(...)`
or `CustomMessageLoop(...)` on the builder. Without a message loop call the `FormBaseMessageLoop` is used.

### Overview of available Message Loops

| Name                        | Description                                                                 | UpdateTypes         | Use Case / Special Features                   |
|-----------------------------|-----------------------------------------------------------------------------|---------------------|-----------------------------------------------|
| **FormBaseMessageLoop**     | The default loop for most applications. Reacts to messages, edits, and callback queries. | Message, EditedMessage, CallbackQuery, BusinessMessage, EditedBusinessMessage | Full support for form events, actions, attachments, etc. |
| **MinimalMessageLoop**      | Calls only the active form's `Load` method.                             | All                 | For very simple bots or special scenarios     |
| **MiddlewareBaseMessageLoop** | Flexible, middleware-based loop. Allows custom processing chains.           | All                 | Ideal for complex, modular bots               |
| **FullMessageLoop**         | Reacts to all update types and triggers all relevant events.                | All                 | For maximum control and special cases         |

---

### FormBaseMessageLoop

The default loop processes messages, edits and callback queries. See [FormBase events and overrides](#formbase-events-and-overrides) for the call order and the conditions for each method.


---

### MinimalMessageLoop

This loop calls only the active form's `Load` method. Use it when you do not need automatic control handling, callback routing or rendering.


---

### MiddlewareBaseMessageLoop

A message loop based on the middleware principle. You can flexibly add your own processing steps (middlewares). Especially suitable for complex bots that require authentication, logging, or custom routing logic.

#### Available Middleware Options

You can compose your own message processing pipeline using the following extension methods:

| Method                                      | Description                                                                                   |
|----------------------------------------------|-----------------------------------------------------------------------------------------------|
| `.Use(Func<MessageContainer, Func<Task>, Task> middleware)` | Add a custom middleware delegate to the pipeline.                                              |
| `.UseValidUpdateTypes(params UpdateType[])`  | Only continue the pipeline for specific `UpdateType`s.                                        |
| `.UseBotCommands()`                         | Handles bot commands and triggers the `OnBotCommand` event if a known command is received.    |
| `.UseForms([IExternalActionManager])`        | Runs the form processing pipeline with an optional external action manager. |
| `.UsePreLoad()`                             | Calls only the active form's `PreLoad` method.                                            |
| `.UseLoad()`                                | Calls `LoadControls` and `Load` on the active form.                                    |
| `.UseAttachments(params MessageType[])`      | Handles only specific attachment types (Photo, Audio, Video, Contact, Location, Document).    |
| `.UseAllAttachments()`                      | Handles all supported attachment types.                                                       |
| `.UseActions()`                             | Handles only action events (e.g., button clicks).                                             |
| `.UseRender()`                              | Calls `RenderControls` and `Render` on the active form.                            |
| `.UseActionManager(IExternalActionManager)`  | Integrates an external action manager for unhandled actions.                                  |

You can chain these methods to build exactly the message processing pipeline you need.  
For custom logic, use `.Use(...)` and insert your own delegate.

All extension methods are defined in [`TelegramBotBase.MessageLoops.Extensions.MiddlewareBaseMessageLoopExtensions`](TelegramBotBase/MessageLoops/Extensions/MiddlewareBaseMessageLoopExtensions.cs).

---

### FullMessageLoop

The most comprehensive message loop. Reacts to all update types and triggers all relevant events. Usually only needed for special cases where every type of update should be handled individually.


---

### Creating a Custom Message Loop

If you need full control over how updates are processed, you can implement your own message loop by creating a class that implements the `IMessageLoopFactory` interface.

**Example:**
```csharp
public class CustomMessageLoop : IMessageLoopFactory
{
    public UpdateType[] ConfigureUpdateTypes()
    {
        return Update.AllTypes;
    }

    public async Task MessageLoop(BotBase bot, IDeviceSession session, UpdateResult ur, MessageResult mr)
    {
        var activeForm = session.ActiveForm;

        //Loading Event
        await activeForm.Load(mr);
    }
}
```

**Usage:**
```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
        .CustomMessageLoop(new CustomMessageLoop())
        .WithStartForm<StartForm>()
        .DefaultCommands()
        .UseEnglish()
        .UseThreadPool()
        .Build();

await bot.Start();
```

>**Note:**  
>The choice of message loop depends on the desired feature set and the complexity of your bot. For most applications, `FormBaseMessageLoop` or the middleware approach is recommended.
>
>For more details and examples, see the [Examples](#examples) section.

## Special Forms

Choose a dialog based on the response you need from the user.

![AlertDialog asks for acknowledgement, PromptDialog collects text and ConfirmDialog offers two choices.](.github/images/concepts/dialogs.svg)


- [AlertDialog](#alert-dialog)
  Just a simple dialog with one Button.

- [AutoCleanForm](#autocleanform)
  Remove old prompts or menus while keeping selected messages in the chat.

- [PromptDialog](#prompt-dialog)
  A simple dialog which will show a message and then wait for a text input (response).

- [ConfirmDialog](#confirm-dialog)
  A simple dialog which is able to show multiple buttons and a text message. The user could select one option and will
  get redirected to a different form, depending on the click.

> **Note**: 
Please check out the ModalDialogNavigation example in the [Examples/ModalDialogNavigation](Examples/ModalDialogNavigation) file. 


### Alert Dialog

<img src=".github/images/alertdialog.PNG" />

```csharp
AlertDialog ad = new AlertDialog("This is a message", "Ok");

ad.ButtonClicked += async (s, en) =>
{
    var fto = new TestForm2();
    await this.NavigateTo(fto);
};

await this.NavigateTo(ad);
```

### AutoCleanForm

`AutoCleanForm` extends `FormBase` and tracks message IDs in `OldMessages`. By default it removes the bot’s previous prompts at the next `PreLoad` and leaves the user’s replies alone.

![The user answers Paris. OnEveryCall removes the city prompt at PreLoad, OnLeavingForm waits for Closed, and None leaves the prompt in the chat. BotOnly keeps the user’s reply in all three cases.](.github/images/concepts/auto-clean-form.svg)

**When should messages disappear?** Set `DeleteMode` using `EDeleteMode` from `TelegramBotBase.Enums`.

| Mode | Cleanup trigger | Example |
| --- | --- | --- |
| `OnEveryCall` (default) | `PreLoad`, before the next `Load` | Replace a question with the next one. |
| `OnLeavingForm` | The form’s `Closed` event | Keep instructions visible until the user leaves the menu. |
| `None` | Only an explicit `await MessageCleanup()` | Clear a conversation at a checkpoint you choose. |

The trigger matters: `MinimalMessageLoop` skips `PreLoad`. If you override `PreLoad`, call `await base.PreLoad(message)` to keep automatic cleanup. Opening a modal does not close the parent, and [session eviction](#session-limits) skips `Closed` entirely.

**Which messages should disappear?** `DeleteSide` filters device events: `EDeleteSide.BotOnly` (default) tracks `MessageSent`, `UserOnly` tracks `MessageReceived`, and `Both` tracks both. The default update path does not raise `MessageReceived`. To include a specific incoming text message, call `AddMessage(message.MessageId)` in `Load`. Telegram’s deletion rules still apply.

**Keep a receipt, remove the menu.** In an `AutoCleanForm` subclass, choose the cleanup mode in the constructor. After sending a confirmation, remove its ID from the cleanup list so it survives navigation:

```csharp
public class CheckoutForm : AutoCleanForm
{
    public CheckoutForm()
    {
        DeleteMode = EDeleteMode.OnLeavingForm;
        DeleteSide = EDeleteSide.BotOnly;
    }

    public async Task FinishAsync(FormBase nextForm)
    {
        var receipt = await Device.Send("Order confirmed.");
        LeaveMessage(receipt.MessageId);
        await NavigateTo(nextForm);
    }
}
```

`LeaveLastMessage()` removes the most recently tracked ID, which is not necessarily the last bot message. `AddMessage(...)` accepts either a message or its ID. `MessageCleanup()` requests deletion of the tracked messages and clears the list.

### Prompt Dialog

<img src=".github/images/promptdialog.PNG" />

```csharp
PromptDialog pd = new PromptDialog("Please tell me your name ?");

pd.Completed += async (s, en) =>
{
    await this.Device.Send("Hello " + pd.Value);
};

await this.OpenModal(pd);
```

### Confirm Dialog

<img src=".github/images/confirmdialog.PNG" />

```csharp
ConfirmDialog cd = new ConfirmDialog("Please confirm", new ButtonBase("Ok", "ok"), new ButtonBase("Cancel", "cancel"));

cd.ButtonClicked += async (s, en) =>
{
    var tf = new TestForm2();

    // Remember only to navigate from the current running form. (here it is the prompt dialog, cause we have left the above already)
    await cd.NavigateTo(tf);
};

await this.NavigateTo(cd);
```

## Controls

![A ToggleButton changes a setting, a ButtonGrid offers a choice of cities and a ProgressBar shows upload progress.](.github/images/concepts/controls.svg)

### Label

A minimal control which allows to manage a classic "text" message and update its later without having to keep track of the message id.

<img src=".github/images/label.gif?raw=true" style="width:500px" />

Check the example project [TelegramBotBase.Test/Tests/Controls/LabelForm.cs](TelegramBotBase.Test/Tests/Controls/LabelForm.cs)

### Progress Bar

<img src=".github/images/progressbar.PNG?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/ProgressTest.cs](TelegramBotBase.Test/Tests/ProgressTest.cs)

### Calendar Picker

<img src=".github/images/calendarpicker.PNG?raw=true" />

<img src=".github/images/calendarpicker.gif?raw=true" />


Check the example project [TelegramBotBase.Test/Tests/Controls/CalendarPickerForm.cs](TelegramBotBase.Test/Tests/Controls/CalendarPickerForm.cs)

### Month Picker

<img src=".github/images/monthpicker1.PNG?raw=true" />
<img src=".github/images/monthpicker2.PNG?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/Controls/MonthPickerForm.cs](TelegramBotBase.Test/Tests/Controls/MonthPickerForm.cs)

### Tree View

<img src=".github/images/treeview1.PNG?raw=true" />
<img src=".github/images/treeview2.PNG?raw=true" />
<img src=".github/images/treeview3.PNG?raw=true" />
<img src=".github/images/treeview4.PNG?raw=true" />    

Check the example project [TelegramBotBase.Test/Tests/Controls/TreeViewForms.cs](TelegramBotBase.Test/Tests/Controls/TreeViewForms.cs)

### Toggle Button

<img src=".github/images/togglebutton.gif?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/Controls/ToggleButtonForm.cs](TelegramBotBase.Test/Tests/Controls/ToggleButtonForm.cs)

### Button Grid

<img src=".github/images/buttongrid.gif?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/Controls/ButtonGridForm.cs](TelegramBotBase.Test/Tests/Controls/ButtonGridForm.cs)

#### Paging & Searching

<img src=".github/images/buttongrid_pagingfilter.gif?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/Controls/ButtonGridPadingForm.cs](TelegramBotBase.Test/Tests/Controls/ButtonGridPagingForm.cs)

### Tagged Button Grid

<img src=".github/images/taggedbuttongrid.gif?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/Controls/ButtonGridTagForm.cs](TelegramBotBase.Test/Tests/Controls/ButtonGridTagForm.cs)

### Checked Button List

<img src=".github/images/checkedbuttonlist.gif?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/Controls/CheckedButtonListForm.cs](TelegramBotBase.Test/Tests/Controls/CheckedButtonListForm.cs)

### Multi Toggle Button

<img src=".github/images/multitogglebutton.gif?raw=true" />

Check the example project [TelegramBotBase.Test/Tests/Controls/MultiToggleButtonForm.cs](TelegramBotBase.Test/Tests/Controls/MultiToggleButtonForm.cs)


## Localizations

The current available languages for controls are:

- English (Default)
- German
- Persian
- Russian
- Ukrainian
- Belarusian

You can add other languages easily by creating a subclass of the [TelegramBotBase/Localizations/Localization.cs](TelegramBotBase/Localizations/Localization.cs) class.

To set the language, call `UseEnglish()`, `UseGerman()`, `UsePersian()`, `UseRussian()`, `UseUkrainian()`,
`UseBelarusian()` or `UseLanguage(localization)` on the builder. The builder sets the *Language* property of the static
[TelegramBotBase/Localizations/Default.cs](TelegramBotBase/Localizations/Default.cs) class when `Build()` is called.
Without a language call the current `Default.Language` is used, which is English unless you change it.

## Groups

For groups, there are multiple different tools which help to work with and allows bot also to manage
"Single-User" chats and group chats.

### Splitter Form

An easy way to switch between a *Single-User* form and one for managing a group is the SplitterForm base class.
It calls special methods which you can override and then move from there to the form you need.

The OpenGroup method is the *backup* if OpenChannel or OpenSupergroup is not overridden. Same for Open, it is "backup"
if none of the previous methods has been overridden.

```csharp
public class Start : SplitterForm
{
    public override async Task<bool> Open(MessageResult e)
    {
        var st = new Menu();
        await this.NavigateTo(st);

        return true;
    }

    public override async Task<bool> OpenGroup(MessageResult e)
    {
        var st = new Groups.LinkReplaceTest();
        await this.NavigateTo(st);

        return true;
    }

    public override Task<bool> OpenChannel(MessageResult e)
    {
        return base.OpenChannel(e);
    }

    public override Task<bool> OpenSupergroup(MessageResult e)
    {
        return base.OpenSupergroup(e);
    }
}
```

### Group Form

For managing groups there's a base class called `GroupForm`. This one has special events which should make it
easier to work with groups and channels.
In the Example project there's a simple example for deleting an url written by a user and incrementing an internal
counter. At
every url he writes he gets blocked for a small amount of time and the message gets deleted. At 3 failures, the user
gets
kicked of the group and blocked.

```csharp
public class GroupForm : FormBase
{
    public override async Task Load(MessageResult message)
    {
        switch (message.MessageType)
        {
            case Telegram.Bot.Types.Enums.MessageType.ChatMembersAdded:
                await OnMemberChanges(new MemberChangeEventArgs(Telegram.Bot.Types.Enums.MessageType.ChatMembersAdded, message, message.RawMessageData.Message.NewChatMembers));
                break;

            case Telegram.Bot.Types.Enums.MessageType.ChatMemberLeft:
                await OnMemberChanges(new MemberChangeEventArgs(Telegram.Bot.Types.Enums.MessageType.ChatMemberLeft, message, message.RawMessageData.Message.LeftChatMember));
                break;

            case Telegram.Bot.Types.Enums.MessageType.ChatPhotoChanged:
            case Telegram.Bot.Types.Enums.MessageType.ChatPhotoDeleted:
            case Telegram.Bot.Types.Enums.MessageType.ChatTitleChanged:
            case Telegram.Bot.Types.Enums.MessageType.MigratedFromGroup:
            case Telegram.Bot.Types.Enums.MessageType.MigratedToSupergroup:
            case Telegram.Bot.Types.Enums.MessageType.MessagePinned:
            case Telegram.Bot.Types.Enums.MessageType.GroupCreated:
            case Telegram.Bot.Types.Enums.MessageType.SupergroupCreated:
            case Telegram.Bot.Types.Enums.MessageType.ChannelCreated:
                await OnGroupChanged(new GroupChangedEventArgs(message.MessageType, message));
                break;

            default:
                OnMessage(message);
                break;
        }
    }

    public virtual async Task OnMemberChanges(MemberChangeEventArgs e)
    {
    }

    public virtual async Task OnGroupChanged(GroupChangedEventArgs e)
    {
    }

    public virtual async Task OnMessage(MessageResult e)
    {
    }
}
```

## Statemachine and Sessions

Depending on the use-cases and the overall structure of a Telegram Bot, it is essential to have some kind of session
serialization or state machine to keep the user context after bot restarts (i.e. due to updates) or crashes.
For this, we have some structures which fit into the current environment.

### Statemachines

There are two built-in state machines you could use. A state machine is a kind of serializer which saves
the important session data in a reusable structure like JSON or XML.

#### JSONStateMachine

It is easy to use too, but it works for complex datatypes, because it saves their namespaces and additional type info
into the JSON file. Existing SimpleJSON state files are read and written in their original format.

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .UseJSON(AppContext.BaseDirectory + "config\\states.json")
    .UseEnglish()
    .Build();

await bot.Start();
```

#### XMLStateMachine

The last one should work like the others.

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .UseXML(AppContext.BaseDirectory + "config\\states.xml")
    .UseEnglish()
    .Build();

await bot.Start();
```

### Interfaces

There are two interfaces, one for the StateMachine itself, which is useful to build a custom one for a different
datatype and one for implementing into a form which should be invoked with events.

#### IStateMachine

Is the basic StateMachine interface, it has two methods `SaveFormStates(SaveStatesEventArgs e)`
and `LoadFormStates()`, nothing fancy, just simple calls. Implement both methods with your own
serialization process.

```csharp
public interface IStateMachine
{
    void SaveFormStates(SaveStatesEventArgs e);

    StateContainer LoadFormStates();
}
```

#### IStateForm

When implemented, this will invoke one of these two methods: `LoadState(LoadStateEventArgs e)`
or `SaveState(SaveStateEventArgs e)`.
They have methods to load or save data from the statemachine of the current form.

```csharp
public interface IStateForm
{
    void LoadState(LoadStateEventArgs e);
    void SaveState(SaveStateEventArgs e);
}
```

### Attributes

If you don't want to implement the `IStateForm` interface, because there are maybe *just* one or two properties you want
to
keep and restore, use the following attributes.

#### SaveState

This will let the engine know that you want to keep and restore this field automatically. Unlike the IStateForm
methods, you have no option to manipulate data.

```csharp
[SaveState]
public long UserId { get; set; }
```

#### IgnoreState

Due to the fact that Attribute implementation and interaction is optional, you want to let the engine maybe know that
you don't want to keep a specific form. So it should get *lost*. This attribute will help you here, add it to the form
class, and it will not get serialized, even if it implements IStateForm or the SaveState attributes.

```csharp
[IgnoreState]
public class Registration : STForm
{
}
```

## Session Lifetime and Limits

Every user or group writing to the bot gets a device session holding its active form (with all controls, its
dependency injection scope and its state). `BotBase.Sessions` (`SessionManager`) keeps them in
`SessionList`, a thread-safe `ConcurrentDictionary<long, IDeviceSession>`. `IDeviceSession.LastAction` holds the time
(UTC) of the last update of the device.

Session limits are configured with the builder:

| Builder method                 | Behavior                                                                                         |
|--------------------------------|--------------------------------------------------------------------------------------------------|
| (none)                         | Keeps all sessions in memory until they end. This is the default.                                |
| `.WithDefaultSessionLimits()`  | Recommended defaults: evicts sessions idle for 30 minutes and keeps at most 10.000 sessions.     |
| `.WithSessionLimits(...)`      | Your own limits, see below.                                                                      |

For bots with many users, configure session limits.

### Ending sessions

`EndSessionAsync` ends a session: it removes it, raises `BotBase.SessionEnds`, closes the active form (`OnClosed`)
and disposes all forms of the session including their dependency injection scopes. A saved state of the device gets
discarded, so the next update starts a fresh session with the start form.

```csharp
bot.SessionEnds += (s, e) =>
{
    Console.WriteLine($"Session {e.DeviceId} ended: {e.Reason}"); // Manual, Idle or Capacity
};

// e.g. within a "logout" button handler
await bot.Sessions.EndSessionAsync(Device.DeviceId);
```

Calling it from within an update of the same session is safe: closing and disposal happen once the update has been
processed. Ending an unknown device does nothing and returns `false`.

### Session limits

Add `.WithSessionLimits(...)` (or `.WithDefaultSessionLimits()`) to the builder:

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .DefaultCommands()
    .UseJSON(AppContext.BaseDirectory + "config\\states.json")
    .UseEnglish()
    .UseThreadPool()
    .WithSessionLimits(l =>
    {
        l.IdleTimeout = TimeSpan.FromMinutes(30);     // evict sessions without updates for 30 minutes
        l.MaxSessions = 10_000;                       // keep at most 10.000 sessions in memory
        l.SweepInterval = TimeSpan.FromMinutes(1);    // how often idle sessions are looked for (default)
    })
    .Build();
```

| Setting         | Description                                                                                                           |
|-----------------|-----------------------------------------------------------------------------------------------------------------------|
| `IdleTimeout`   | Sessions without any update for longer than this get evicted by a background sweeper. `null` disables it.             |
| `MaxSessions`   | When a new session exceeds this number, the least recently active sessions get evicted right away. `null` disables it. |
| `SweepInterval` | Interval of the background sweeper, which runs between `bot.Start()` and `bot.Stop()`. Defaults to one minute.         |

Evictions are silent: forms get disposed (including their dependency injection scopes), but `OnClosed` is not
called and no message gets sent, edited or deleted. `SessionEnds` is raised with `ESessionEndReason.Idle` or
`ESessionEndReason.Capacity`. `bot.Sessions.EvictSessions()` runs an eviction pass manually.

A session currently processing an update is never evicted. Without a state machine, the next update of an evicted
device starts a fresh session with the start form.

### Opting out of eviction

Sessions showing a form marked with `[KeepAlive]`, or whose form returns `false` for `CanEvict`, are never evicted
(but can still be ended manually). `MaxSessions` can be exceeded temporarily in this case.

```csharp
[KeepAlive]
public class PaymentForm : FormBase
{
}

public class UploadForm : FormBase
{
    public bool UploadRunning { get; set; }

    public override bool CanEvict => !UploadRunning;
}
```

### Session limits and state machines

![When a session times out, the state machine saves its state. The next update restores the session without raising SessionBegins.](.github/images/concepts/sessions.svg)

With session limits and a state machine configured, the state of an evicted session gets saved and the session gets
restored on the next update of the device, instead of starting over. Restored sessions don't raise `SessionBegins`.

- Plain state machines (`IStateMachine`, like the JSON and XML ones) are read once at startup. Their states (and the
  ones of evicted sessions) are kept as lightweight entries in memory until the device writes again, and are included
  when the sessions get saved.
- State machines implementing `IDeviceStateMachine` load nothing at startup. States get loaded per device on the first
  update, evicted sessions are saved one by one, and saving all sessions only updates the states of active sessions
  instead of replacing all stored states.

```csharp
public interface IDeviceStateMachine : IStateMachine
{
    void SaveFormState(StateEntry state);

    StateEntry LoadFormState(long deviceId);   // null if there is none

    void RemoveFormState(long deviceId);
}
```

Without session limits, states are loaded at startup and saved in bulk.

### Forms holding other forms

All forms reachable from a session are disposed together with it: the active and previous form, the stack of a
`NavigationController` and the parent of a `ModalDialog`. If your own form keeps references to other forms, override
`GetLinkedForms`:

```csharp
public class WizardForm : FormBase
{
    private readonly List<FormBase> _steps = new();

    protected override IEnumerable<FormBase> GetLinkedForms()
    {
        foreach (var form in base.GetLinkedForms())
        {
            yield return form;
        }

        foreach (var step in _steps)
        {
            yield return step;
        }
    }
}
```

---

## Navigation and NavigationController

![PushAsync adds Matches above Team details. PopAsync returns to Team details, with Teams still at the bottom of the stack.](.github/images/concepts/navigation.svg)

### As of now

As from earlier topics on this readme you already know the default way for (cross) navigation between Forms.
It will look something like this:

```csharp
var f = new FormBase();
await this.NavigateTo(f);
```

Depending on the model and structure of your bot, it can make sense, to have more linear navigation instead of *cross*-navigation.

For example, you have a bot which shows a list of football teams. And when clicking on it, you want to open the team
details and the latest matches.

After the matches, you want to maybe switch to different teams and take a look at their statistics and matches.

At some point, you *just* want to get back to the first team, so like on Android you're clicking the "back" button
multiple
times.

This can become really complicated, when not having some controller below which handle these "Push/Pop" calls.

That's why we have a NavigationController class which manages these situations and the stack.

### Usage

First, you need to create a NavigationController instance at the same position in code, where you want to start the
navigation.

You will use the current FormBase instance as a root class within the constructor, so you can later come back to this
one.

**Tip**: *You can also add a completely new instance of i.e. a main menu form here to get back to it then. So you are
free to choose.*

We are using the same `FormBase` instance as above.

```csharp
var nc = new NavigationController(this);
var f = new FormBase();

// Replace the current form in the context with the controller.
await this.NavigateTo(nc);

// Push the new from onto the stack to render it
nc.PushAsync(f);
```

Later to open a new form use `PushAsync` again:

```csharp
await this.NavigationController.PushAsync(newForm);
```

When you want to go back one Form on the stack use `PopAsync`:

```csharp
await this.NavigationController.PopAsync();
```

> **Notice**: *By default the `NavigationController` has `ForceCleanupOnLastPop` enabled, which means that when the stack
is
again at 1 (due to `PopAsync` or `PopToRootAsync` calls) it will replace the controller automatically with the root form
you
have given to the constructor at the beginning.*



## Threading & Performance

Efficient threading and task management are essential for building responsive and scalable Telegram bots. The framework provides flexible options to control how updates and messages are processed, allowing you to balance simplicity and performance according to your needs.

### Threading Options

You can configure the threading model during bot setup using the builder methods:

- Without a threading call all updates are processed sequentially on a single thread. This is the default and is recommended for simple bots, bots with non-thread-safe resources, or when strict message order is required.
- `.UseThreadPool()`: Enables concurrent processing of updates using the .NET thread pool. This improves throughput and responsiveness for high-traffic bots or when handling long-running operations.
- `.UseThreadPool(workerThreads, ioThreads)`: Fine-tune the number of worker and I/O threads for advanced scenarios with specific concurrency requirements.

> **Warning:**  
> When using `.UseThreadPool()`, updates may be processed in parallel and the original message order is no longer
> guaranteed. Make sure your forms and handlers are thread-safe and avoid shared mutable state without synchronization.

**Example:**
```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .DefaultCommands()
    .UseEnglish()
    .UseThreadPool() // or leave it out for a single thread
    .Build();
```
### Performance Considerations

- **Single-threaded mode** is simple and safe, but may become a bottleneck under heavy load.
- **Thread pool mode** allows multiple updates to be processed in parallel, increasing scalability. However, ensure your code is thread-safe and avoid shared mutable state.
- Use `async`/`await` for all I/O-bound operations (such as network calls or database access) to prevent blocking threads and improve overall throughput.
- Avoid blocking calls like `Thread.Sleep` or `.Result`/`.Wait()` on tasks, as these can degrade performance and cause deadlocks.
- For CPU-bound work, consider offloading to background tasks using `Task.Run` if needed.

### Best Practices

- Prefer `async` methods throughout your forms and message handlers.
- Minimize shared state or protect it with proper synchronization (e.g., locks) if using thread pool mode.
- Test your bot under expected load to choose the optimal threading model.
- For most bots, start with the single thread default and switch to `UseThreadPool()` if you observe performance issues.




---

## Request Dispatcher

Every outgoing call to the Telegram Bot API (sending, editing, deleting messages, and so on) is routed through a
request dispatcher before it reaches Telegram. The dispatcher is responsible for keeping the bot within Telegram's
rate limits, retrying automatically on `HTTP 429 Too Many Requests` responses, and bounding how many requests are in
flight at once. When requests have to wait, the built-in throttling dispatchers serve them by
[priority](#request-priority), so UI updates are not stuck behind bulk traffic.

> **Note:**  
> If none of the request dispatchers is selected, `DefaultRequestDispatcher` is used.


### Overview of available Dispatchers

| Name                        | Description                                                                 | Rate Limiting                                              | Use Case                                                  |
|------------------------------|-------------------------------------------------------------------------------|--------------------------------------------------------------|--------------------------------------------------------------|
| **DefaultRequestDispatcher** | Bounds concurrency and retries automatically on `HTTP 429` responses. Waiting requests are served by priority. | Concurrency limit + global pause on `HTTP 429`                     | Lightweight bots, low/moderate traffic                       |
| **FullRequestDispatcher**    | Extends `DefaultRequestDispatcher` with global, per-chat, and per-group throttling. | Global msgs/sec, per-chat msgs/sec, per-group msgs/min | Bots that broadcast to many chats or post frequently in groups |
| **DirectDispatcher**         | Sends every request immediately. Priority is ignored.                         | None                                                          | Bots that handle limits and retries themselves                |
| **Custom dispatcher**        | Your own `IRequestDispatcher` implementation.                                | Whatever you implement                                        | Custom backoff strategies, metrics, etc.                      |

---

### RequestDispatcherSettings

All built-in dispatchers are configured through a single `RequestDispatcherSettings` object:

```csharp
public class RequestDispatcherSettings
{
    // --- Concurrency and retry: used by every dispatcher (Default and Full) ---

    // Max Bot API requests allowed in flight at once. Telegram may hold a throttled group request open for up to
    // a minute, so a small pool lets a few busy groups stall every other chat
    public int MaxConcurrentRequests { get; set; } = 30;

    // How many times a request is retried after a HTTP 429 before giving up
    public int MaxRetryAttempts { get; set; } = 3;

    // If true, waits exactly as long as Telegram's retry_after value says; if false, uses FallbackRetryAfter
    public bool RespectRetryAfterHeader { get; set; } = true;

    // Wait time used before a retry when no retry_after value is available
    public TimeSpan FallbackRetryAfter { get; set; } = TimeSpan.FromSeconds(5);

    // If true, a HTTP 429 pauses ALL outgoing requests bot-wide for retry_after seconds, not just the offending chat.
    // Telegram's 429s are scoped to a single chat, so by default only the offending request waits
    public bool GlobalPauseOn429 { get; set; } = false;

    // How long a queued request waits before it is promoted by one priority level, so low priorities cannot starve.
    // Promotion never goes above UI. Zero or negative disables aging
    public TimeSpan PriorityAgingInterval { get; set; } = TimeSpan.FromSeconds(2);

    // --- Rate limiting: used by FullRequestDispatcher only ---

    // Max requests per second across all chats combined (Telegram's global limit, ~30/sec)
    public int MaxRequestsPerSecond { get; set; } = 30;

    // Max requests per second to a single private chat. Telegram accepts bursts of ~30 messages to one user
    // without a 429, so 5/sec keeps a wide margin while staying responsive
    public int MaxRequestsPerSecondPerChat { get; set; } = 5;

    // Max requests per second to a single group, supergroup or channel (Telegram paces groups at ~1/sec)
    public int MaxRequestsPerSecondPerGroup { get; set; } = 1;

    // How long an idle chat's rate limiter stays cached before being evicted to free memory
    public TimeSpan ChatLimiterCacheTimeout { get; set; } = TimeSpan.FromMinutes(5);

    // Max requests per minute to a single group, supergroup or channel (Telegram's per-group limit, ~20/min)
    public int MaxRequestsPerMinutePerGroup { get; set; } = 20;

    // Same as ChatLimiterCacheTimeout, but for per-group rate limiters
    public TimeSpan GroupLimiterCacheTimeout { get; set; } = TimeSpan.FromMinutes(10);
}
```

> **Note:**  
> Telegram's official guidance recommends avoiding more than 1 message per second in a single chat, 
> allows bots up to about 20 messages per minute in a group, and caps bulk broadcasts at roughly 
> 30 messages per second unless paid broadcasts are enabled (see the [Bots FAQ](https://core.telegram.org/bots/faq#broadcasting-to-users) for details).
> If your bot has been granted higher limits, adjust the settings accordingly.
>
> In practice Telegram is more lenient in private chats than the 1/sec guidance suggests: measured against the live
> API, bursts of ~30 messages to one user went through without a `HTTP 429`, and Telegram slowed its responses
> instead of rejecting requests after that. In groups it paces messages at ~1/sec and 20/min by holding requests
> open, and answers `HTTP 429` (with `retry_after` of a few seconds) only once ~30 requests are queued for that group.
> The defaults reflect this: 5/sec for private chats, 1/sec and 20/min for groups and channels.

---

### DefaultRequestDispatcher

Wraps every outgoing call in a concurrency limiter sized to `MaxConcurrentRequests`, and retries automatically when
Telegram responds with `HTTP 429`, honoring the `retry_after` value it returns. By default only the request that got
the `HTTP 429` waits, since Telegram scopes these responses to a single chat. Enable `GlobalPauseOn429` to pause
*all* outgoing traffic for `retry_after` seconds instead.

Without a dispatcher call the `DefaultRequestDispatcher` with default settings is used:

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .DefaultCommands()
    .UseEnglish()
    .Build();
```

With custom settings:

```csharp
.UseDefaultRequestDispatcher(new RequestDispatcherSettings
{
    MaxConcurrentRequests = 20,
    MaxRetryAttempts = 5
})
```

---

### FullRequestDispatcher

Extends `DefaultRequestDispatcher` with global, per-chat, and per-group throttling, keeping the bot within
Telegram's documented and community-observed limits. Per-chat and per-group limiter instances are cached and
evicted after `ChatLimiterCacheTimeout`/`GroupLimiterCacheTimeout` of inactivity, so memory usage stays bounded even
as the bot talks to more and more chats over time. Groups, supergroups and channels are recognized by their negative
chat id, so group limits apply even to sessions that have not received a message yet (e.g. broadcasts).

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .UseFullRequestDispatcher() // uses default settings
    .DefaultCommands()
    .UseEnglish()
    .Build();
```

With custom settings:

```csharp
.UseFullRequestDispatcher(new RequestDispatcherSettings
{
    MaxRequestsPerSecond = 30,
    MaxRequestsPerSecondPerChat = 5,
    MaxRequestsPerSecondPerGroup = 1,
    MaxRequestsPerMinutePerGroup = 20
})
```

> **Warning:**  
> If you disable `RespectRetryAfterHeader` or set aggressive custom limits above Telegram's actual limits, your bot
> may still receive `HTTP 429` responses. `FullRequestDispatcher` reduces the *likelihood* of hitting them, it does not
> eliminate the need for retry handling.

---

### Direct Dispatcher

Does not perform any rate limiting or retry logic. Use this only if you want to handle concurrency and retries yourself.

```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .UseDirectDispatcher()
    .DefaultCommands()
    .UseEnglish()
    .Build();
```


---

### Request Priority

![DefaultRequestDispatcher and FullRequestDispatcher select the highest eligible priority: Critical, UI, Normal, then Background. DirectDispatcher skips the queue.](.github/images/concepts/request-priority.svg)

Every request has a `RequestPriority`. Priority only matters while requests are waiting, i.e. when the concurrency
limit or a rate limit is exhausted: the next free slot goes to the highest priority, and requests of the same
priority keep their arrival order.

| Priority     | Meant for                                                        |
|--------------|------------------------------------------------------------------|
| `Critical`   | Requests with a hard deadline, e.g. answering callback queries   |
| `UI`         | Interactive updates the user is waiting for: edits, deletes, chat actions |
| `Normal`     | Default for everything else                                      |
| `Background` | Bulk or non-urgent traffic such as broadcasts                    |

How waiting requests are scheduled by `DefaultRequestDispatcher` and `FullRequestDispatcher`:

- A request blocked only by its *own* chat or group limit is skipped, so one busy chat never holds up the others.
- A request that waited longer than `PriorityAgingInterval` is promoted one level, so `Background` traffic cannot
  starve. Promotion never goes above `UI`, which keeps `Critical` ahead of everything.
- A request retried after `HTTP 429` keeps its original place in the queue.
- A cancelled request leaves the queue immediately.

`DirectDispatcher` has no queue and ignores priority.

Framework methods already use sensible defaults, for example `ConfirmAction` is `Critical`, and `Edit`,
`EditReplyMarkup`, `DeleteMessage`, `SetAction` and `HideReplyKeyboard` are `UI`. Every `DeviceSession` method that
sends a request accepts an optional `priority` parameter to override it:

```csharp
// A form update the user is looking at
await Device.Send("Saved!", priority: RequestPriority.UI);

// A broadcast that may wait
foreach (var session in bot.Sessions.SessionList.Values)
{
    await session.Send("Weekly digest", priority: RequestPriority.Background);
}

// Raw calls through the dispatcher
await Device.Dispatch(c => c.SendPoll(Device.DeviceId, "Lunch?", options), priority: RequestPriority.Normal);
```

---

### Calling Telegram API Methods

Besides the framework's own `DeviceSession` methods, supported, non-obsolete request methods of the `Telegram.Bot` client are available
as an extension method. They are generated at compile time from the referenced `Telegram.Bot` version, route through
the request dispatcher (throttling, `HTTP 429` retry and priority), and take an optional `priority` as their last
parameter. They live in the `TelegramBotBase` namespace, so add `using TelegramBotBase;` if your code is outside it.

**Chat methods** (the Telegram method takes a `chatId`) are extensions on `IDeviceSession`. `chatId` is filled in
with the session's `DeviceId`:

```csharp
await Device.SendPoll("Lunch?", new InputPollOption[] { "Pizza", "Sushi" });
await Device.PinChatMessage(messageId, priority: RequestPriority.UI);
```

**User methods** (the Telegram method takes a `userId` but no `chatId`) are also extensions on `IDeviceSession`.
`userId` is filled in with `DeviceId`, so they only work in private chats and throw `InvalidOperationException` in
groups and channels:

```csharp
await Device.VerifyUser("Verified customer");
var photos = await Device.GetUserProfilePhotos();
```

To call one for a group member, dispatch it with their user id:

```csharp
await Device.Dispatcher.Dispatch(c => c.VerifyUser(memberUserId, "Verified customer"));
```

**Bot-level methods** (not bound to a chat or user, e.g. `GetMe`, `SetMyCommands`, `AnswerInlineQuery`,
`GetStickerSet`, or inline-message edits) are extensions on `IRequestDispatcher`:

```csharp
var me = await bot.RequestDispatcher.GetMe();
await bot.RequestDispatcher.AnswerInlineQuery(query.Id, results); // Critical by default
```

Default priorities follow the table above: query answers (`AnswerCallbackQuery`, `AnswerInlineQuery`,
`AnswerPreCheckoutQuery`, `AnswerShippingQuery`, `AnswerWebAppQuery`) are `Critical`; `EditMessageText`,
`EditMessageCaption`, `EditMessageMedia`, `EditMessageReplyMarkup`, `DeleteMessage`, `DeleteMessages` and
`SendChatAction` are `UI`; everything else is `Normal`.

> **Note:**  
> Update polling (`ReceiveAsync`, `StartReceiving`, `GetUpdates`, `DropPendingUpdates`), file downloads
> (`GetInfoAndDownloadFile`, `DownloadAndDecryptPassportFileAsync`), `Close` and `LogOut` are not wrapped. A long
> poll would hold a dispatcher slot for its whole timeout. Call them on the client directly.

> **Tip:**  
> The generated code is not written to disk by default. Browse it in your IDE under
> *Dependencies → Analyzers → TelegramBotBase.SourceGenerators*, or build with
> `-p:EmitCompilerGeneratedFiles=true` and look in `obj/.../generated/`.

---

### Creating a Custom Dispatcher

If you need custom behavior, such as logging, metrics, or a different backoff strategy, implement
your own dispatcher by creating a class that implements the `IRequestDispatcher` interface. Wrapping an existing
dispatcher, as below, lets you add behavior without reimplementing rate limiting and priority scheduling from scratch.
Pass `priority` through to the inner dispatcher, or the requests lose their priority.

**Example:**
```csharp
public class LoggingRequestDispatcher : IRequestDispatcher
{
    private readonly IRequestDispatcher _inner;

    public LoggingRequestDispatcher(IRequestDispatcher inner)
    {
        _inner = inner;
    }

    public Task Dispatch(IDeviceSession ds, Func<ITelegramBotClient, Task> request, CancellationToken ct = default,
        RequestPriority priority = RequestPriority.Normal)
    {
        Console.WriteLine($"Dispatching {priority} request for chat {ds.DeviceId}");

        return _inner.Dispatch(ds, request, ct, priority);
    }

    public Task<T> Dispatch<T>(IDeviceSession ds, Func<ITelegramBotClient, Task<T>> request, CancellationToken ct = default,
        RequestPriority priority = RequestPriority.Normal)
    {
        Console.WriteLine($"Dispatching {priority} request for chat {ds.DeviceId}");

        return _inner.Dispatch(ds, request, ct, priority);
    }

    public Task Dispatch(Func<ITelegramBotClient, Task> request, CancellationToken ct = default,
        RequestPriority priority = RequestPriority.Normal)
    {
        return _inner.Dispatch(request, ct, priority);
    }

    public Task<T> Dispatch<T>(Func<ITelegramBotClient, Task<T>> request, CancellationToken ct = default,
        RequestPriority priority = RequestPriority.Normal)
    {
        return _inner.Dispatch(request, ct, priority);
    }
}
```

To change the limits themselves instead of wrapping, derive from `DefaultRequestDispatcher` or
`FullRequestDispatcher` and override `TryOccupySpot`/`ReleaseSpot`. `TryOccupySpot` must not block: return
`SlotAttempt.Acquired`, `SlotAttempt.BlockedForSession` (only this chat is limited) or `SlotAttempt.BlockedGlobally`
(nothing can start), and call `SignalSlotAvailable()` whenever a limit frees up outside of `ReleaseSpot`, so waiting
requests are re-checked.

**Usage:**
```csharp
var bot = BotBaseBuilder.Create("{YOUR API KEY}")
    .WithStartForm<StartForm>()
    .UseCustomRequestDispatcher(client => new LoggingRequestDispatcher(
        new FullRequestDispatcher(new RequestDispatcherSettings(), client)))
    .DefaultCommands()
    .UseEnglish()
    .Build();

await bot.Start();
```

You can also pass a pre-built dispatcher instance directly instead of a factory:

```csharp
.UseCustomRequestDispatcher(myDispatcherInstance)
```

---

## Action Manager

The Action Manager is a simple way to manage unhandled action calls in a bot.

As well you can handle notifications with inline buttons, which will be shown to the user from outside of a messageloop.

i.E. you have a bot which is running in a group and you want to notify the user about a new message or event.


See [More details](/TelegramBotBase.Extensions.ActionManager/Readme.md)

Source code: [TelegramBotBase.Extensions.ActionManager/](/TelegramBotBase.Extensions.ActionManager/)


---

## Extensions

### TelegramBotBase.Extensions.Images

Extends the base package with some additional image methods like SendPhoto (using Bitmap)

[![NuGet version (TelegramBotBase)](https://img.shields.io/nuget/v/TelegramBotBase.Extensions.Images.svg?style=flat-square)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Images/)
[![Downloads](https://img.shields.io/nuget/dt/TelegramBotBase.Extensions.Images.svg?style=flat-square&label=Package%20Downloads)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Images)

Source code: [TelegramBotBase.Extensions.Images/](/TelegramBotBase.Extensions.Images/)

Nuget package: [https://www.nuget.org/packages/TelegramBotBase.Extensions.Images/](https://www.nuget.org/packages/TelegramBotBase.Extensions.Images/)

---

### TelegramBotBase.Extensions.Images.IronSoftware

Extends the base package with some additional image methods like SendPhoto (using Bitmap)

Important: This extension uses the IronSoftware drawing library.

> **Note:**  
> IronSoftware is a third-party product with its own licensing terms and may require a commercial license for
> production use. Please review the [IronSoftware licensing](https://ironsoftware.com/) before deploying this extension.

[![NuGet version (TelegramBotBase)](https://img.shields.io/nuget/v/TelegramBotBase.Extensions.Images.IronSoftware.svg?style=flat-square)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Images.IronSoftware/)
[![Downloads](https://img.shields.io/nuget/dt/TelegramBotBase.Extensions.Images.IronSoftware.svg?style=flat-square&label=Package%20Downloads)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Images.IronSoftware)

[https://www.nuget.org/packages/TelegramBotBase.Extensions.Images.IronSoftware/](https://www.nuget.org/packages/TelegramBotBase.Extensions.Images.IronSoftware/)

Source code: [TelegramBotBase.Extensions.Images.IronSoftware/](TelegramBotBase.Extensions.Images.IronSoftware/)

Nuget package: [https://www.nuget.org/packages/TelegramBotBase.Extensions.IronSoftware/](https://www.nuget.org/packages/TelegramBotBase.Extensions.IronSoftware/)

---

Project: [open source](TelegramBotBase.Extensions.Images/)

### TelegramBotBase.Extensions.Serializer.Database.MSSQL

A session serializer for Microsoft SQL Server. Supports per device states (`IDeviceStateMachine`), so with
[session limits](#session-limits-and-state-machines) states are loaded on demand and evicted sessions are saved one by one.

[![NuGet version (TelegramBotBase)](https://img.shields.io/nuget/v/TelegramBotBase.Extensions.Serializer.Database.MSSQL.svg?style=flat-square)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.MSSQL/)
[![Downloads](https://img.shields.io/nuget/dt/TelegramBotBase.Extensions.Serializer.Database.MSSQL.svg?style=flat-square&label=Package%20Downloads)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.MSSQL)

Source code: [TelegramBotBase.Extensions.Serializer.Database.MSSQL/](/TelegramBotBase.Extensions.Serializer.Database.MSSQL/)

Nuget package: [https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.MSSQL/](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.MSSQL/)

---

### TelegramBotBase.Extensions.Serializer.Database.PostgreSql

A session serializer for PostgreSql Server. Supports per device states (`IDeviceStateMachine`), so with
[session limits](#session-limits-and-state-machines) states are loaded on demand and evicted sessions are saved one by one.

[![NuGet version (TelegramBotBase)](https://img.shields.io/nuget/v/TelegramBotBase.Extensions.Serializer.Database.PostgreSql.svg?style=flat-square)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.PostgreSql/)
[![Downloads](https://img.shields.io/nuget/dt/TelegramBotBase.Extensions.Serializer.Database.PostgreSql.svg?style=flat-square&label=Package%20Downloads)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.PostgreSql)

Source code: [TelegramBotBase.Extensions.Serializer.Database.PostgreSql/](/TelegramBotBase.Extensions.Serializer.Database.PostgreSql/)

Nuget package: [https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.PostgreSql/](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Database.PostgreSql/)

Credits: [@Kataane](https://github.com/Kataane)

---

### TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson

A session serializer that stores the states in a JSON file using Newtonsoft.Json, for bots that depend on
Newtonsoft.Json for their session data. Select it with `UseNewtonsoftJson()` or `UseNewtonsoftJson(path)` on the builder.

[![NuGet version (TelegramBotBase)](https://img.shields.io/nuget/v/TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson.svg?style=flat-square)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson/)
[![Downloads](https://img.shields.io/nuget/dt/TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson.svg?style=flat-square&label=Package%20Downloads)](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson)

Source code: [TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson/](/TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson/)

Nuget package: [https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson/](https://www.nuget.org/packages/TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson/)


### TelegramBotBase.Extensions.ActionManager

A simple action manager to manage unhandled action calls in a bot.

[![NuGet version (TelegramBotBase)](https://img.shields.io/nuget/v/TelegramBotBase.Extensions.ActionManager.svg?style=flat-square)](https://www.nuget.org/packages/TelegramBotBase.Extensions.ActionManager/)
[![Downloads](https://img.shields.io/nuget/dt/TelegramBotBase.Extensions.ActionManager.svg?style=flat-square&label=Package%20Downloads)](https://www.nuget.org/packages/TelegramBotBase.Extensions.ActionManager)

Source code: [TelegramBotBase.Extensions.ActionManager/](/TelegramBotBase.Extensions.ActionManager/)

Nuget package: [https://www.nuget.org/packages/TelegramBotBase.Extensions.ActionManager/](https://www.nuget.org/packages/TelegramBotBase.Extensions.ActionManager/)


---

Project: [open source](TelegramBotBase.Extensions.Serializer.Database.MSSQL/)

## Test Project

There is a "TelegramBotBase.Test" project inside the repository which includes minimal examples for all controls available.
Check it out to get a brief overview about all possibilities.


- [TelegramBotBase.Test](TelegramBotBase.Test)

## Examples

You can find all example projects in the "Examples" subfolder.

Will allow you to run specific system commands or run/kill processes via Bot. Also has a simple authentication mechanism
with one password.

- [Examples/SystemCommandsBot](Examples/SystemCommandsBot)

Example using minimal dotnet console template with EntityFramework and Dependency Injection.

- [Examples/EFCoreBot](Examples/EFCoreBot)

Will delete Join and Leave messages automatically in groups.

- [Examples/JoinHiderBot](Examples/JoinHiderBot)

When you want to update forms async without any user interaction (message/action) before. Use the new InvokeMessageLoop
method of BotBase.

- [Examples/AsyncFormUpdates](Examples/AsyncFormUpdates)


Having already a web application and want to add a TelegramBot side-by-side with it running ? Here is an example how you could do it.

- [Examples/BotAndWebApplication](Examples/BotAndWebApplication)

Want to use Inline- and ReplyMarkup at the same time ? Here is an example how you can do that:

- [Examples/InlineAndReplyCombination](Examples/InlineAndReplyCombination)


Alpha: Full Dependency Injection example within this framework.

- [Examples/DependencyInjection](Examples/DependencyInjection)

Several bots built with the `MiddlewareBaseMessageLoop`, each with its own middleware chain.

- [Examples/MiddlewareBaseBot](Examples/MiddlewareBaseBot)

Navigating between forms with modal dialogs.

- [Examples/ModalDialogNavigation](Examples/ModalDialogNavigation)

Watches a directory and sends a message to the configured devices when a file changes.

- [Examples/FileWatcher](Examples/FileWatcher)
