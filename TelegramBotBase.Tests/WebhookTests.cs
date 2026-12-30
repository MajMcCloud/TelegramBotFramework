using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using TelegramBotBase.Builder;
using TelegramBotBase.Extensions.AspNetCore;
using TelegramBotBase.RequestDispatchers;
using TelegramBotBase.Tests.Infrastructure;

namespace TelegramBotBase.Tests;

public class WebhookTests
{
    private const string BotToken = "1234567890:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    private const string Url = "https://example.com/bot/webhook";
    private const string Secret = "webhook_secret-42";
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(5);

    [Fact]
    public void Build_ReportsInvalidWebhookSettingsAndConflictingReceivingMode()
    {
        var builder = BotBaseBuilder.Create(BotToken)
                                    .WithStartForm<TrackingForm>()
                                    .WithWebhook("http://example.com/bot", "invalid secret", maxConnections: 101)
                                    .UseThreadPool();

        var error = Assert.Throws<BotBaseBuilderException>(() => builder.Build());

        Assert.Contains(error.Errors, message => message.Contains("HTTPS"));
        Assert.Contains(error.Errors, message => message.Contains("secret token"));
        Assert.Contains(error.Errors, message => message.Contains("maximum connections"));
        Assert.Contains(error.Errors, message => message.Contains("UseThreadPool"));
        Assert.DoesNotContain("invalid secret", error.Message);
    }

    [Theory]
    [InlineData("http://*:0")]
    [InlineData("http://*:899/hook")]
    [InlineData("http://+:899?key=value")]
    [InlineData("http://*:899@localhost")]
    [InlineData("http://127.0.0.1:0")]
    [InlineData("https://127.0.0.1:9000")]
    [InlineData("http://127.0.0.1:9000/hook")]
    [InlineData("http://127.0.0.1:9000?key=value")]
    [InlineData("http://user@localhost:9000")]
    public void Build_RejectsInvalidLocalListenerAddresses(string listenUrl)
    {
        var builder = BotBaseBuilder.Create(BotToken)
                                    .WithStartForm<TrackingForm>()
                                    .WithWebhook(Url, Secret, listenUrl: listenUrl);

        var error = Assert.Throws<BotBaseBuilderException>(() => builder.Build());
        Assert.Contains(error.Errors, message => message.Contains("Webhook listener"));
    }

    [Fact]
    public async Task Webhook_ExposesLocalAddressAndRegistersOnlyPublicUrl()
    {
        using var api = new TestTelegramApi();
        using var httpClient = new HttpClient(api);
        const string publicUrl = "https://example.com/custom/hook?source=bot";
        var listenUrl = GetLocalAddress();
        var bot = CreateBuilder(httpClient, new TestMessageLoop())
                  .WithWebhook(publicUrl, Secret, listenUrl: listenUrl)
                  .Build();

        Assert.Equal("/custom/hook", bot.WebhookPath);
        Assert.Equal(listenUrl, bot.WebhookListenUrl);
        await bot.Start();
        try
        {
            var registration = Assert.Single(api.Requests);
            using var body = JsonDocument.Parse(registration.Body);
            Assert.Equal(publicUrl, body.RootElement.GetProperty("url").GetString());
            Assert.DoesNotContain(listenUrl, registration.Body);
        }
        finally
        {
            await bot.Stop();
        }
    }

    [Fact]
    public void Webhook_DefaultsToLoopbackListener()
    {
        var bot = BotBaseBuilder.Create(BotToken).WithStartForm<TrackingForm>().WithWebhook(Url, Secret).Build();
        Assert.Equal("http://127.0.0.1:8080", bot.WebhookListenUrl);
    }

    [Fact]
    public async Task Listener_ValidatesRequestsAndDispatchesUpdatesAcrossRestarts()
    {
        using var api = new TestTelegramApi { RejectRegistration = true };
        using var telegram = new HttpClient(api);
        var loop = new TestMessageLoop();
        var address = GetLocalAddress();
        var bot = CreateBuilder(telegram, loop)
            .WithWebhook("https://example.com/custom/hook?source=bot", Secret, listenUrl: address)
            .Build();

        await Assert.ThrowsAsync<ApiRequestException>(() => bot.Start());
        api.RejectRegistration = false;
        using var client = new HttpClient { BaseAddress = new Uri(address), Timeout = TestTimeout };
        await bot.Start();
        try
        {
            using var wrongPath = await client.PostAsync("/bot/webhook", null);
            Assert.Equal(HttpStatusCode.NotFound, wrongPath.StatusCode);
            using var wrongMethod = await client.GetAsync("/custom/hook");
            Assert.Equal(HttpStatusCode.MethodNotAllowed, wrongMethod.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(client, null));
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(client, ["wrong"]));
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(client, [Secret, Secret]));
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, await PostAsync(client, [Secret], "{}", "text/plain"));
            Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, [Secret], "{"));
            Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, [Secret], "{}"));
            Assert.Equal(0, loop.Invocations);
            Assert.Equal(HttpStatusCode.OK, await PostAsync(client, [Secret]));
            Assert.Equal(1, loop.Invocations);
        }
        finally
        {
            await bot.Stop().WaitAsync(TestTimeout);
        }

        await bot.Start();
        try
        {
            Assert.Equal(HttpStatusCode.OK, await PostAsync(client, [Secret]));
            Assert.Equal(1, loop.Invocations);
            var next = UpdateJson.Replace("\"update_id\":1", "\"update_id\":2");
            Assert.Equal(HttpStatusCode.OK, await PostAsync(client, [Secret], next));
            Assert.Equal(2, loop.Invocations);
        }
        finally
        {
            await bot.Stop().WaitAsync(TestTimeout);
        }
    }

    [Fact]
    public async Task Listener_StopWaitsForUpdateAndRespondsBeforeClosing()
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loop = new TestMessageLoop
        {
            Handler = (_, _, _) =>
            {
                entered.TrySetResult();
                return release.Task;
            }
        };
        var address = GetLocalAddress();
        var bot = CreateBuilder(telegram, loop)
            .WithWebhook("https://example.com/custom/hook", Secret, listenUrl: address)
            .Build();
        using var client = new HttpClient { BaseAddress = new Uri(address), Timeout = TestTimeout };
        await bot.Start();
        try
        {
            var response = PostAsync(client, [Secret]);
            await entered.Task.WaitAsync(TestTimeout);
            var queued = PostAsync(client, [Secret], UpdateJson.Replace("\"update_id\":1", "\"update_id\":2"));
            await Task.Delay(150);
            var stop = bot.Stop();
            Assert.False(stop.IsCompleted);
            release.SetResult();
            Assert.Equal(HttpStatusCode.OK, await response);
            Assert.Equal(HttpStatusCode.OK, await queued);
            Assert.Equal(2, loop.Invocations);
            await stop.WaitAsync(TestTimeout);
        }
        finally
        {
            release.TrySetResult();
            await bot.Stop().WaitAsync(TestTimeout);
        }
    }

    [Fact]
    public async Task Listener_StopReleasesPortWithIncompleteBody()
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var address = new Uri(GetLocalAddress());
        var bot = CreateBuilder(telegram, new TestMessageLoop())
            .WithWebhook("https://example.com/custom/hook", Secret, listenUrl: address.AbsoluteUri)
            .Build();
        await bot.Start();
        using var client = new System.Net.Sockets.TcpClient();
        try
        {
            await client.ConnectAsync(address.Host, address.Port);
            var stream = client.GetStream();
            var headers = "POST /custom/hook HTTP/1.1\r\n" +
                          $"Host: {address.Authority}\r\n" +
                          $"X-Telegram-Bot-Api-Secret-Token: {Secret}\r\n" +
                          "Content-Type: application/json\r\nContent-Length: 100\r\n" +
                          "Expect: 100-continue\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(headers));
            var response = new byte[128];
            var count = await stream.ReadAsync(response).AsTask().WaitAsync(TestTimeout);
            Assert.Contains("100 Continue", Encoding.ASCII.GetString(response, 0, count));
            await stream.WriteAsync("{"u8.ToArray());
            // Let the listener enter its next socket read before requesting shutdown.
            await Task.Delay(150);
            await bot.Stop().WaitAsync(TestTimeout);
        }
        finally
        {
            client.Close();
            await bot.Stop().WaitAsync(TestTimeout);
        }

        await bot.Start();
        await bot.Stop().WaitAsync(TestTimeout);
    }

    [Fact]
    public async Task CustomHost_ValidatesSecretBeforeReadingAndLeavesStreamOpen()
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var loop = new TestMessageLoop();
        var bot = CreateBuilder(telegram, loop).WithWebhook(Url, Secret, listenUrl: null).Build();
        await bot.Start();
        try
        {
            using var body = new MemoryStream(Encoding.UTF8.GetBytes(UpdateJson));
            Assert.Equal(HttpStatusCode.Unauthorized, await bot.HandleWebhookAsync("wrong", body));
            Assert.Equal(HttpStatusCode.Unauthorized,
                         await bot.HandleWebhookAsync("wrong", body, "text/plain", default));
            Assert.Equal(HttpStatusCode.UnsupportedMediaType,
                         await bot.HandleWebhookAsync(Secret, body, "text/plain", default));
            Assert.Equal(0, body.Position);
            Assert.Equal(HttpStatusCode.OK, await bot.HandleWebhookAsync(Secret, body));
            Assert.True(body.CanRead);
            Assert.Equal(1, loop.Invocations);
        }
        finally
        {
            await bot.Stop();
        }

        using var lateBody = new MemoryStream(Encoding.UTF8.GetBytes(UpdateJson));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, await bot.HandleWebhookAsync(Secret, lateBody));
        Assert.Equal(1, loop.Invocations);
    }

    private const string UpdateJson = """
        {"update_id":1,"message":{"message_id":1,"date":1,"chat":{"id":42,"type":"private"},"text":"hello"}}
        """;

    private static async Task<HttpStatusCode> PostAsync(HttpClient client, string[] secrets, string body = UpdateJson,
                                                        string contentType = "application/json")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/custom/hook")
        {
            Content = new StringContent(body, Encoding.UTF8, contentType)
        };
        if (secrets != null)
        {
            request.Headers.Add("X-Telegram-Bot-Api-Secret-Token", secrets);
        }

        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAndStop_UseWebhookRegistrationInsteadOfPolling(bool deleteOnStop)
    {
        using var api = new TestTelegramApi();
        using var httpClient = new HttpClient(api);
        var bot = CreateBuilder(httpClient, new TestMessageLoop())
                  .WithWebhook(Url, Secret, listenUrl: null, maxConnections: 5, deleteOnStop: deleteOnStop)
                  .ConfigureNetworking(options => options.DropPendingUpdates = true)
                  .Build();
        bot.Client.AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery];

        Assert.Null(bot.WebhookListenUrl);
        Assert.True(bot.IsValidWebhookSecret(Secret));
        Assert.False(bot.IsValidWebhookSecret(null));
        Assert.False(bot.IsValidWebhookSecret("Webhook_secret-42"));
        Assert.False(bot.IsValidWebhookSecret($"{Secret},{Secret}"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => bot.HandleUpdateAsync(CreateUpdate(1, 1)));

        await bot.Start();
        await bot.Start();
        await bot.Stop();
        await bot.Stop();

        var registration = api.Requests.First();
        Assert.Equal("setWebhook", registration.Method);
        using var body = JsonDocument.Parse(registration.Body);
        Assert.Equal(Url, body.RootElement.GetProperty("url").GetString());
        Assert.Equal(Secret, body.RootElement.GetProperty("secret_token").GetString());
        Assert.Equal(5, body.RootElement.GetProperty("max_connections").GetInt32());
        Assert.True(body.RootElement.GetProperty("drop_pending_updates").GetBoolean());
        Assert.Equal(new[] { "message", "callback_query" },
                     body.RootElement.GetProperty("allowed_updates").EnumerateArray().Select(type => type.GetString()));
        Assert.Equal(deleteOnStop ? ["setWebhook", "deleteWebhook"] : new[] { "setWebhook" },
                     api.Requests.Select(request => request.Method));
        await Assert.ThrowsAsync<InvalidOperationException>(() => bot.HandleUpdateAsync(CreateUpdate(1, 1)));
    }

    [Fact]
    public async Task Start_OpensAFreshCertificateOnEachRegistration()
    {
        using var api = new TestTelegramApi();
        using var httpClient = new HttpClient(api);
        var streams = new List<MemoryStream>();
        var bot = CreateBuilder(httpClient, new TestMessageLoop())
                  .WithWebhook(Url, Secret, listenUrl: null, certificateFactory: () =>
                  {
                      var stream = new MemoryStream("public certificate"u8.ToArray());
                      streams.Add(stream);
                      return new InputFileStream(stream, "public.pem");
                  })
                  .Build();

        await bot.Start();
        await bot.Stop();
        await bot.Start();
        await bot.Stop();

        Assert.Equal(2, streams.Count);
        Assert.All(streams, stream => Assert.False(stream.CanRead));
        Assert.Equal(2, api.Requests.Count);
        Assert.All(api.Requests, request =>
        {
            Assert.Equal("setWebhook", request.Method);
            Assert.Contains("public.pem", request.Body);
            Assert.Contains("public certificate", request.Body);
        });
    }

    [Fact]
    public async Task Start_CanBeRetriedAfterRegistrationFails()
    {
        using var api = new TestTelegramApi { RejectRegistration = true };
        using var httpClient = new HttpClient(api);
        var loop = new TestMessageLoop();
        var bot = CreateBuilder(httpClient, loop).WithWebhook(Url, Secret, listenUrl: null).Build();

        await Assert.ThrowsAsync<ApiRequestException>(() => bot.Start());
        await Assert.ThrowsAsync<InvalidOperationException>(() => bot.HandleUpdateAsync(CreateUpdate(1, 1)));

        api.RejectRegistration = false;
        await bot.Start();
        await bot.HandleUpdateAsync(CreateUpdate(1, 1));
        await bot.Stop();

        Assert.Equal(1, loop.Invocations);
    }

    [Fact]
    public async Task HandleUpdate_SerializesEachDeviceAndStopDrainsAdmittedUpdates()
    {
        using var api = new TestTelegramApi();
        using var httpClient = new HttpClient(api);
        using var cancellation = new CancellationTokenSource();
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var received = new ConcurrentQueue<int>();
        var loop = new TestMessageLoop
        {
            Handler = async (_, _, update) =>
            {
                received.Enqueue(update.RawData.Id);
                if (update.RawData.Id == 1)
                {
                    firstStarted.SetResult();
                    await finishFirst.Task;
                }
            }
        };
        var bot = CreateBuilder(httpClient, loop).WithWebhook(Url, Secret, listenUrl: null).Build();
        await bot.Start();
        bot.Client.MessageLoop += (_, _) => Task.CompletedTask;

        try
        {
            var first = bot.HandleUpdateAsync(CreateUpdate(1, 1));
            await firstStarted.Task.WaitAsync(TestTimeout);
            var second = bot.HandleUpdateAsync(CreateUpdate(1, 2));
            var canceled = bot.HandleUpdateAsync(CreateUpdate(1, 3), cancellation.Token);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled.WaitAsync(TestTimeout));

            await bot.HandleUpdateAsync(CreateUpdate(2, 4)).WaitAsync(TestTimeout);
            Assert.Equal(new[] { 1, 4 }, received);
            Assert.False(first.IsCompleted);
            Assert.False(second.IsCompleted);

            var stop = bot.Stop();
            Assert.False(stop.IsCompleted);
            await Assert.ThrowsAsync<InvalidOperationException>(() => bot.HandleUpdateAsync(CreateUpdate(2, 5)));

            finishFirst.SetResult();
            await Task.WhenAll(first, second, stop).WaitAsync(TestTimeout);
            Assert.Equal(new[] { 1, 4, 2 }, received);
        }
        finally
        {
            finishFirst.TrySetResult();
            await bot.Stop().WaitAsync(TestTimeout);
        }
    }

    [Fact]
    public async Task Start_StillPollsByDefault()
    {
        using var api = new TestTelegramApi();
        using var httpClient = new HttpClient(api);
        var bot = CreateBuilder(httpClient, new TestMessageLoop()).Build();

        Assert.Null(bot.WebhookPath);
        Assert.Null(bot.WebhookListenUrl);
        Assert.False(bot.IsValidWebhookSecret(Secret));
        await bot.Start();
        try
        {
            await api.PollStarted.Task.WaitAsync(TestTimeout);
            Assert.Equal("getUpdates", Assert.Single(api.Requests).Method);
            await Assert.ThrowsAsync<InvalidOperationException>(() => bot.HandleUpdateAsync(CreateUpdate(1, 1)));
        }
        finally
        {
            await bot.Stop();
        }

        await api.PollCanceled.Task.WaitAsync(TestTimeout);
    }

    [Theory]
    [InlineData(null, "/custom/hook")]
    [InlineData("/internal/hook", "/internal/hook")]
    public async Task AspNetCore_UsesExistingServerAndMapsWebhookPath(string path, string expectedPath)
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loop = new TestMessageLoop
        {
            Handler = (_, _, _) =>
            {
                received.SetResult();
                return Task.CompletedTask;
            }
        };
        var address = GetLocalAddress();
        var bot = CreateBuilder(telegram, loop)
            .WithWebhook("https://example.com/custom/hook?source=bot", Secret, listenUrl: address)
            .Build();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(address);
        builder.Services.AddTelegramBot(bot, path);
        await using var app = builder.Build();
        app.MapGet("/health", () => "ready");
        await app.StartAsync();
        try
        {
            Assert.Same(bot, app.Services.GetRequiredService<BotBase>());
            using var client = new HttpClient { BaseAddress = new Uri(address), Timeout = TestTimeout };
            Assert.Equal("ready", await client.GetStringAsync("/health"));
            using var body = new StringContent(UpdateJson, Encoding.UTF8, "application/json");
            using var rejected = await client.PostAsync(expectedPath, body);
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
            client.DefaultRequestHeaders.Add("X-Telegram-Bot-Api-Secret-Token", Secret);
            using var response = await client.PostAsync(expectedPath, body);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await received.Task.WaitAsync(TestTimeout);
            Assert.Equal(1, loop.Invocations);
        }
        finally
        {
            await app.StopAsync().WaitAsync(TestTimeout);
        }
    }

    [Fact]
    public async Task AspNetCore_PollingUsesApplicationServicesAndLifecycleHooks()
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var events = new List<string>();
        builder.Services.AddSingleton(events);
        builder.Services.AddTelegramBot(services =>
        {
            Assert.Same(events, services.GetRequiredService<List<string>>());
            return CreateBuilder(telegram, new TestMessageLoop())
                .WithServiceProvider<TrackingForm>(services)
                .Build();
        }, beforeStart: bot =>
        {
            events.Add("starting");
            return Task.CompletedTask;
        }, beforeStop: bot =>
        {
            events.Add("stopping");
            return Task.CompletedTask;
        });

        await using var app = builder.Build();
        await app.StartAsync();
        try
        {
            await api.PollStarted.Task.WaitAsync(TestTimeout);
            Assert.Null(app.Services.GetRequiredService<BotBase>().WebhookPath);
            Assert.Equal("getUpdates", Assert.Single(api.Requests).Method);
        }
        finally
        {
            await app.StopAsync().WaitAsync(TestTimeout);
        }

        await api.PollCanceled.Task.WaitAsync(TestTimeout);
        Assert.Equal(new[] { "starting", "stopping" }, events);
    }

    [Fact]
    public async Task AspNetCore_WaitsForDispatchBeforeRespondingAndSavingSessions()
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loop = new TestMessageLoop
        {
            Handler = async (_, _, update) =>
            {
                started.SetResult();
                await finish.Task;
            }
        };
        var state = new MemoryStateMachine();
        var bot = CreateBuilder(telegram, loop)
            .WithWebhook("https://example.com/custom/hook", Secret)
            .UseSerialization(state)
            .Build();
        var builder = WebApplication.CreateBuilder();
        var address = GetLocalAddress();
        builder.WebHost.UseUrls(address);
        builder.Services.AddTelegramBot(bot);
        await using var app = builder.Build();
        using var client = new HttpClient { BaseAddress = new Uri(address), Timeout = TestTimeout };
        await app.StartAsync();

        Task stop = null;
        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(client, null));
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(client, ["wrong"]));
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(client, [Secret, Secret]));
            Assert.Equal(HttpStatusCode.UnsupportedMediaType, await PostAsync(client, [Secret], "{}", "text/plain"));
            Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, [Secret], "{"));
            Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, [Secret], "{}"));
            Assert.Equal(0, loop.Invocations);

            var response = PostAsync(client, [Secret]);
            await started.Task.WaitAsync(TestTimeout);
            Assert.False(response.IsCompleted);
            stop = app.StopAsync();
            Assert.False(stop.IsCompleted);
            Assert.Equal(0, state.BulkSaves);

            finish.SetResult();
            Assert.Equal(HttpStatusCode.OK, await response);
        }
        finally
        {
            finish.TrySetResult();
            await (stop ?? app.StopAsync()).WaitAsync(TestTimeout);
        }

        Assert.Equal(1, loop.Invocations);
        Assert.Equal(1, state.BulkSaves);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(42)]
    public async Task Send_OnlyIncludesReplyParametersForExplicitReplies(int replyTo)
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var loop = new TestMessageLoop
        {
            Handler = (_, session, _) => session.Send("hello", replyTo: replyTo)
        };
        var bot = CreateBuilder(telegram, loop).WithWebhook(Url, Secret, listenUrl: null).Build();
        await bot.Start();
        try
        {
            await bot.HandleUpdateAsync(CreateUpdate(1, 1));
            var request = Assert.Single(api.Requests, item => item.Method == "sendMessage");
            using var body = JsonDocument.Parse(request.Body);
            var hasReply = body.RootElement.TryGetProperty("reply_parameters", out var reply);
            Assert.Equal(replyTo != 0, hasReply);
            if (hasReply)
            {
                Assert.Equal(replyTo, reply.GetProperty("message_id").GetInt32());
            }
        }
        finally
        {
            await bot.Stop();
        }
    }

    [Theory]
    [InlineData(400, HttpStatusCode.OK)]
    [InlineData(403, HttpStatusCode.OK)]
    [InlineData(429, HttpStatusCode.ServiceUnavailable)]
    [InlineData(500, HttpStatusCode.ServiceUnavailable)]
    [InlineData(0, HttpStatusCode.InternalServerError)]
    public async Task Webhook_ReportsDispatchFailures(int errorCode, HttpStatusCode expected)
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var loop = new TestMessageLoop
        {
            Handler = (_, _, _) => Task.FromException(errorCode == 0
                ? new InvalidOperationException("Handler failed")
                : new ApiRequestException("Telegram rejected the request", errorCode))
        };
        var bot = CreateBuilder(telegram, loop).WithWebhook(Url, Secret, listenUrl: null).Build();
        var errors = new List<Exception>();
        bot.Exception += (_, args) => errors.Add(args.Error);
        await bot.Start();
        try
        {
            using var body = new MemoryStream(Encoding.UTF8.GetBytes(UpdateJson));
            Assert.Equal(expected, await bot.HandleWebhookAsync(Secret, body));
            Assert.Single(errors);
        }
        finally
        {
            await bot.Stop();
        }
    }

    [Fact]
    public async Task Webhook_RetriesDeliveryAfterSendExhaustsRateLimitRetries()
    {
        using var api = new TestTelegramApi { RateLimitSends = true };
        using var telegram = new HttpClient(api);
        var loop = new TestMessageLoop { Handler = (_, session, _) => session.Send("hello") };
        var bot = CreateBuilder(telegram, loop)
            .UseDefaultRequestDispatcher(new RequestDispatcherSettings { FallbackRetryAfter = TimeSpan.Zero })
            .WithWebhook(Url, Secret, listenUrl: null)
            .Build();
        var errors = new List<Exception>();
        bot.Exception += (_, args) => errors.Add(args.Error);

        async Task<HttpStatusCode> Deliver()
        {
            using var body = new MemoryStream(Encoding.UTF8.GetBytes(UpdateJson));
            return await bot.HandleWebhookAsync(Secret, body);
        }

        await bot.Start();
        try
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, await Deliver());
            Assert.Equal(429, Assert.IsType<ApiRequestException>(Assert.Single(errors)).ErrorCode);
            Assert.Equal(4, api.Requests.Count(request => request.Method == "sendMessage"));

            api.RateLimitSends = false;
            Assert.Equal(HttpStatusCode.OK, await Deliver());
            Assert.Equal(HttpStatusCode.OK, await Deliver());
            Assert.Equal(2, loop.Invocations);
            Assert.Equal(5, api.Requests.Count(request => request.Method == "sendMessage"));
        }
        finally
        {
            await bot.Stop();
        }
    }

    [Fact]
    public async Task PollingDispatcher_ReturnsDefaultAfterRateLimitRetries()
    {
        using var api = new TestTelegramApi { RateLimitSends = true };
        using var telegram = new HttpClient(api);
        var bot = CreateBuilder(telegram, new TestMessageLoop())
            .UseDefaultRequestDispatcher(new RequestDispatcherSettings { MaxRetryAttempts = 0 })
            .Build();

        Assert.Null(await bot.RequestDispatcher.Dispatch(client => client.SendMessage(42, "hello")));
        Assert.Single(api.Requests);
    }

    [Fact]
    public async Task Webhook_OnlySuppressesDuplicatesAfterSuccessfulDispatch()
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loop = new TestMessageLoop();
        loop.Handler = (_, _, _) =>
        {
            if (loop.Invocations == 1)
            {
                return Task.FromException(new InvalidOperationException("Try again"));
            }

            started.TrySetResult();
            return release.Task;
        };
        var bot = CreateBuilder(telegram, loop).WithWebhook(Url, Secret, listenUrl: null).Build();
        await bot.Start();
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => bot.HandleUpdateAsync(CreateUpdate(1, 1)));
            var first = bot.HandleUpdateAsync(CreateUpdate(1, 1));
            await started.Task.WaitAsync(TestTimeout);
            var duplicate = bot.HandleUpdateAsync(CreateUpdate(1, 1));
            release.SetResult();
            await Task.WhenAll(first, duplicate).WaitAsync(TestTimeout);
            await bot.HandleUpdateAsync(CreateUpdate(1, 1));
            Assert.Equal(2, loop.Invocations);
        }
        finally
        {
            release.TrySetResult();
            await bot.Stop();
        }
    }

    [Theory]
    [InlineData("*")]
    [InlineData("+")]
    public async Task Listener_WildcardAcceptsForwardedPublicHost(string host)
    {
        using var api = new TestTelegramApi();
        using var telegram = new HttpClient(api);
        var loop = new TestMessageLoop();
        var address = GetLocalAddress();
        var prefix = $"http://{host}:{new Uri(address).Port}";
        var bot = CreateBuilder(telegram, loop)
            .WithWebhook("https://example.com/custom/hook", Secret, listenUrl: prefix)
            .Build();
        using var client = new HttpClient { BaseAddress = new Uri(address), Timeout = TestTimeout };
        client.DefaultRequestHeaders.Host = "example.com";
        await bot.Start();
        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, await PostAsync(client, null));
            Assert.Equal(HttpStatusCode.OK, await PostAsync(client, [Secret]));
            Assert.Equal(1, loop.Invocations);
        }
        finally
        {
            await bot.Stop().WaitAsync(TestTimeout);
        }
    }

    private static string GetLocalAddress()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";
    }

    private static IBotBaseBuilder CreateBuilder(HttpClient httpClient, TestMessageLoop loop)
    {
        return BotBaseBuilder.Create(BotToken)
                             .WithStartForm<TrackingForm>()
                             .CustomMessageLoop(loop)
                             .ConfigureNetworking(options => options.UseHttpClient(httpClient));
    }

    private static Update CreateUpdate(long chatId, int updateId)
    {
        return new Update
        {
            Id = updateId,
            Message = new Message { Id = updateId, Chat = new Chat { Id = chatId, Type = ChatType.Private } }
        };
    }

    private sealed class TestTelegramApi : HttpMessageHandler
    {
        public ConcurrentQueue<(string Method, string Body)> Requests { get; } = new();

        public TaskCompletionSource PollStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource PollCanceled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool RateLimitSends { get; set; }

        public bool RejectRegistration { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                                                                     CancellationToken cancellationToken)
        {
            var method = request.RequestUri.Segments[^1];
            var body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Enqueue((method, body));

            if (method == "sendMessage" && RateLimitSends)
            {
                return new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent("""{"ok":false,"error_code":429,"description":"Too Many Requests"}""")
                };
            }

            if (method == "sendMessage")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""
                        {"ok":true,"result":{"message_id":2,"date":1,"chat":{"id":1,"type":"private"}}}
                        """)
                };
            }

            if (method == "getUpdates")
            {
                PollStarted.TrySetResult();
                try
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                }
                finally
                {
                    PollCanceled.TrySetResult();
                }
            }

            return RejectRegistration && method == "setWebhook"
                ? new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("""{"ok":false,"error_code":400,"description":"Invalid webhook"}""")
                }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"ok":true,"result":true}""") };
        }
    }
}
