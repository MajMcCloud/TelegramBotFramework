using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using TelegramBotBase.Base;

namespace TelegramBotBase.Tests;

public class MessageResultTests
{
    [Theory]
    [InlineData("hello")]
    [InlineData("/start")]
    public void TextWithoutCommandEntityRemainsAvailableAsPlainText(string text)
    {
        var result = FromMessage(text);

        Assert.Equal(text, result.MessageText);
        Assert.Equal(text, result.Command);
        Assert.False(result.IsBotCommand);
        Assert.Null(result.BotCommand);
        Assert.Empty(result.BotCommandParameters);
    }

    [Theory]
    [InlineData("hello /start", 6)]
    [InlineData("/other /start", 7)]
    public void CommandEntityLaterInMessageDoesNotTriggerCommand(string text, int offset)
    {
        var result = FromMessage(text, CommandEntity(offset, 6));

        Assert.False(result.IsBotCommand);
        Assert.Null(result.BotCommand);
        Assert.Empty(result.BotCommandParameters);
    }

    [Fact]
    public void OnlyTheLeadingCommandEntityIsParsed()
    {
        var result = FromMessage("/start /help", CommandEntity(7, 5), CommandEntity(0, 6));

        Assert.True(result.IsBotCommand);
        Assert.Equal("/start", result.BotCommand);
        Assert.Equal(new[] { "/help" }, result.BotCommandParameters);
        Assert.Equal("/start /help", result.Command);
    }

    [Fact]
    public void GroupCommandUsesEntityLengthForTheArgumentBoundary()
    {
        const string command = "/start@example_bot";
        var result = FromMessage(command + "\nfirst  third", CommandEntity(0, command.Length));

        Assert.True(result.IsBotCommand);
        Assert.True(result.IsBotGroupCommand);
        Assert.Equal("/start", result.BotCommand);
        Assert.Equal(new[] { "first", "", "third" }, result.BotCommandParameters);
    }

    [Fact]
    public void CommandWithoutTrailingTextHasNoParameters()
    {
        var result = FromMessage("/start", CommandEntity(0, 6));

        Assert.True(result.IsBotCommand);
        Assert.False(result.IsBotGroupCommand);
        Assert.Equal("/start", result.BotCommand);
        Assert.Empty(result.BotCommandParameters);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void InvalidEntityLengthDoesNotTriggerCommand(int length)
    {
        var result = FromMessage("/start", CommandEntity(0, length));

        Assert.False(result.IsBotCommand);
        Assert.Null(result.BotCommand);
    }

    [Fact]
    public void CallbackMessageDoesNotTriggerCommand()
    {
        var result = new MessageResult(new Update
        {
            CallbackQuery = new CallbackQuery
            {
                Message = new Message { Text = "/start", Entities = [CommandEntity(0, 6)] }
            }
        });

        Assert.True(result.IsAction);
        Assert.False(result.IsBotCommand);
        Assert.Null(result.BotCommand);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChannelPostUsesChannelIdForBothResults(bool edited)
    {
        var post = new Message { Chat = new Chat { Id = -123, Type = ChatType.Channel } };
        var update = edited ? new Update { EditedChannelPost = post } : new Update { ChannelPost = post };

        Assert.Equal(-123, new UpdateResult(update, null).DeviceId);
        Assert.Equal(-123, new MessageResult(update).DeviceId);
    }

    private static MessageResult FromMessage(string text, params MessageEntity[] entities) =>
        new(new Update { Message = new Message { Text = text, Entities = entities } });

    private static MessageEntity CommandEntity(int offset, int length) =>
        new() { Type = MessageEntityType.BotCommand, Offset = offset, Length = length };
}
