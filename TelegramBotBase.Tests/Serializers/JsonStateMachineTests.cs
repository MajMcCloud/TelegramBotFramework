using System.Text;
using System.Text.Json;
using TelegramBotBase.Args;
using TelegramBotBase.Base;
using TelegramBotBase.Builder;
using TelegramBotBase.Form;
using TelegramBotBase.States;

namespace TelegramBotBase.Tests.Serializers;

public sealed class JsonStateMachineTests : IDisposable
{
    // Shape emitted by the 7.2 SimpleJSON serializer, including a group and mixed state value types.
    private const string LegacyStates = """
        {
          "States": [
            {
              "DeviceId": 123,
              "ChatTitle": "Private chat",
              "Values": { "count": 7, "total": 9000000000, "enabled": true, "ratio": 1.5, "tags": ["first", "second"] },
              "FormUri": "Example.CounterForm",
              "QualifiedName": "Example"
            },
            { "DeviceId": -456, "ChatTitle": "Group chat", "Values": {}, "FormUri": "Example.Start", "QualifiedName": "Example" }
          ],
          "ChatIds": [123],
          "GroupIds": [-456]
        }
        """;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("telegrambotbase-states-");

    private string StatePath => Path.Combine(_directory.FullName, "states.json");

    [Fact]
    public void UseJsonReadsAndUpdatesA7_2SimpleJsonFile()
    {
        File.WriteAllText(StatePath, LegacyStates, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        var bot = BotBaseBuilder.Create("123456:test").WithStartForm<FormBase>().UseJSON(StatePath).Build();

        var states = bot.StateMachine.LoadFormStates();

        Assert.Equal(LegacyStates, File.ReadAllText(StatePath));
        Assert.Equal(new long[] { 123, -456 }, states.States.Select(state => state.DeviceId));
        var privateChat = states.States[0];
        Assert.Equal("Example.CounterForm", privateChat.FormUri);
        Assert.Equal("Example", privateChat.QualifiedName);
        Assert.Equal(7, privateChat.Values["count"]);
        Assert.Equal(9_000_000_000L, privateChat.Values["total"]);
        Assert.Equal(true, privateChat.Values["enabled"]);
        Assert.Equal(1.5d, privateChat.Values["ratio"]);
        Assert.Equal(new[] { "first", "second" }, Assert.IsType<List<string>>(privateChat.Values["tags"]));

        privateChat.Values["count"] = 8;
        bot.StateMachine.SaveFormStates(new SaveStatesEventArgs(states));

        // The updated file retains the original SimpleJSON structure and plain state values.
        using var document = JsonDocument.Parse(File.ReadAllText(StatePath));
        Assert.False(document.RootElement.TryGetProperty("$type", out _));
        var savedStates = document.RootElement.GetProperty("States");
        Assert.Equal(8, savedStates[0].GetProperty("Values").GetProperty("count").GetInt32());
        Assert.Equal(-456, savedStates[1].GetProperty("DeviceId").GetInt64());
        Assert.Equal(8, new JsonStateMachine(StatePath).LoadFormStates().States[0].Values["count"]);
    }

    [Fact]
    public void NewFilesUseTypedJsonAndCanBeSavedAgain()
    {
        var machine = new JsonStateMachine(StatePath);
        Assert.Empty(machine.LoadFormStates().States);
        var states = new StateContainer { States = { new StateEntry { DeviceId = 123, ChatTitle = "Before" } } };
        machine.SaveFormStates(new SaveStatesEventArgs(states));

        using (var document = JsonDocument.Parse(File.ReadAllText(StatePath)))
        {
            Assert.True(document.RootElement.TryGetProperty("$type", out _));
        }

        var reopened = new JsonStateMachine(StatePath);
        var saved = Assert.Single(reopened.LoadFormStates().States);
        Assert.Equal(123, saved.DeviceId);
        Assert.Equal("Before", saved.ChatTitle);

        states.States[0].ChatTitle = "After";
        reopened.SaveFormStates(new SaveStatesEventArgs(states));
        Assert.Equal("After", Assert.Single(reopened.LoadFormStates().States).ChatTitle);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{"States":null}""")]
    public void InvalidFilesAreReportedAndPreserved(string invalidFile)
    {
        File.WriteAllText(StatePath, invalidFile);
        var machine = new JsonStateMachine(StatePath);

        Assert.ThrowsAny<JsonException>(() => machine.LoadFormStates());
        Assert.ThrowsAny<JsonException>(() => machine.SaveFormStates(new SaveStatesEventArgs(new StateContainer())));
        Assert.Equal(invalidFile, File.ReadAllText(StatePath));
    }

    [Fact]
    public void SaveFailurePreservesTheExistingFile()
    {
        File.WriteAllText(StatePath, LegacyStates);
        var machine = new JsonStateMachine(StatePath);
        var states = machine.LoadFormStates();
        states.States[0].Values["unsupported"] = typeof(string);

        Assert.Throws<NotSupportedException>(() => machine.SaveFormStates(new SaveStatesEventArgs(states)));
        Assert.Equal(LegacyStates, File.ReadAllText(StatePath));
        Assert.Single(_directory.GetFiles());
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }
}
