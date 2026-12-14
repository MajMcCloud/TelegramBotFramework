using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using TelegramBotBase.Builder;
using TelegramBotBase.Extensions.ActionManager;
using TelegramBotBase.Extensions.Images.IronSoftware;
using TelegramBotBase.Extensions.Serializer.Database.MSSQL;
using TelegramBotBase.Extensions.Serializer.Database.PostgreSql;
using TelegramBotBase.Extensions.Serializer.Legacy.NewtonsoftJson;
using TelegramBotBase.Form;

var sqlServer = CreateBuilder()
    .UseSqlDatabase("localhost", "package_smoke")
    .WithDefaultSessionLimits()
    .Build();
var postgres = CreateBuilder()
    .UsePostgreSqlDatabase("localhost", 5432, "package_smoke")
    .Build();
var json = CreateBuilder()
    .UseNewtonsoftJson(Path.Combine(AppContext.BaseDirectory, "states.json"))
    .Build();

if (sqlServer.StateMachine is not MssqlSerializer
    || postgres.StateMachine is not PostgreSqlSerializer
    || json.StateMachine is not NewtonsoftJsonStateMachine)
{
    throw new InvalidOperationException("The package extensions did not configure the expected serializers.");
}

using var image = new Image<Rgba32>(1, 1);
using var png = await image.ToStream();
if (png.Length == 0)
{
    throw new InvalidOperationException("The packaged image extension did not write a PNG.");
}

Console.WriteLine($"The package set builds bots and loads {typeof(TelegramBotBase.Extensions.Images.ImageExtensions).Assembly.GetName().Name}.");

static IBotBaseBuilder CreateBuilder()
{
    return BotBaseBuilder.Create("123456:placeholder")
        .WithStartForm<FormBase>()
        .DefaultMessageLoop(ExternalActionManager.Configure(_ => { }));
}
