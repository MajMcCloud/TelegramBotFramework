using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace TelegramBotBase.Base;

public class MessageResult : ResultBase
{
    private int _botCommandLength;

    public MessageResult(Update update)
    {
        UpdateData = update;

        init();
    }

    void init()
    {
        IsAction = UpdateData.CallbackQuery != null;

        var message = UpdateData.Message;
        var text = message?.Text;
        if (string.IsNullOrEmpty(text) || text[0] != '/')
            return;

        var commandEntity = message.Entities?.FirstOrDefault(entity => entity.Type == MessageEntityType.BotCommand &&
                                                                       entity.Offset == 0);
        if (commandEntity == null || commandEntity.Length < 2 || commandEntity.Length > text.Length)
            return;

        _botCommandLength = commandEntity.Length;
        var command = text.Substring(0, _botCommandLength);
        var botNameSeparator = command.LastIndexOf('@');

        IsBotCommand = true;
        IsBotGroupCommand = botNameSeparator >= 0;
        BotCommand = IsBotGroupCommand ? command.Substring(0, botNameSeparator) : command;
    }

    public Update UpdateData { get; private set; }

    /// <summary>
    ///     Returns the Device/ChatId
    /// </summary>
    public override long DeviceId =>
        UpdateData?.Message?.Chat?.Id
        ?? UpdateData?.EditedMessage?.Chat.Id
        ?? UpdateData?.BusinessConnection?.UserChatId 
        ?? UpdateData?.BusinessMessage?.Chat?.Id 
        ?? UpdateData?.EditedBusinessMessage?.Chat?.Id
        ?? UpdateData?.ChannelPost?.Chat?.Id
        ?? UpdateData?.EditedChannelPost?.Chat?.Id
        ?? UpdateData?.CallbackQuery?.Message?.Chat.Id
        ?? Device?.DeviceId
        ?? 0;

    /// <summary>
    ///     The message id
    /// </summary>
    public override int MessageId =>
        UpdateData?.Message?.MessageId
        ?? Message?.MessageId
        ?? UpdateData?.CallbackQuery?.Message?.MessageId
        ?? UpdateData?.BusinessMessage?.MessageId
        ?? UpdateData?.EditedBusinessMessage?.MessageId
        ?? 0;

    /// <summary>
    ///     Compatibility alias for <see cref="MessageText"/>. Use <see cref="BotCommand"/> for the parsed command.
    /// </summary>
    public string Command => MessageText;

    public string MessageText => UpdateData?.Message?.Text ?? "";

    public MessageType MessageType => Message?.Type ?? MessageType.Unknown;

    public override Message Message =>
        UpdateData?.Message
        ?? UpdateData?.EditedMessage
        ?? UpdateData?.BusinessMessage
        ?? UpdateData?.EditedBusinessMessage
        ?? UpdateData?.ChannelPost
        ?? UpdateData?.EditedChannelPost
        ?? UpdateData?.CallbackQuery?.Message;

    /// <summary>
    ///     Is this an action ? (i.e. button click)
    /// </summary>
    public bool IsAction { get; private set; }

    /// <summary>
    ///     Whether the incoming text message starts with a Telegram bot command entity.
    /// </summary>
    public bool IsBotCommand { get; private set; }

    /// <summary>
    ///     Whether the leading bot command includes an @bot_username suffix.
    /// </summary>
    public bool IsBotGroupCommand { get; private set; }

    /// <summary>
    ///     The space-separated arguments following the leading bot command entity.
    /// </summary>
    public List<string> BotCommandParameters
    {
        get
        {
            var text = MessageText;
            if (!IsBotCommand || text.Length <= _botCommandLength)
            {
                return new List<string>();
            }

            var argumentsStart = char.IsWhiteSpace(text[_botCommandLength]) ? _botCommandLength + 1 : _botCommandLength;
            return text.Substring(argumentsStart).Split(' ').ToList();
        }
    }

    /// <summary>
    ///     The leading bot command text without the @bot_username suffix, or <see langword="null"/> if absent.
    /// </summary>
    public string BotCommand { get; private set; }

    /// <summary>
    ///     Returns if this message will be used on the first form or not.
    /// </summary>
    public bool IsFirstHandler { get; set; } = true;

    public bool Handled { get; set; } = false;

    public string RawData => UpdateData?.CallbackQuery?.Data;

    public T GetData<T>()
        where T : class
    {
        T cd = null;
        try
        {
            cd = JsonSerializer.Deserialize<T>(RawData);

            return cd;
        }
        catch
        {
        }

        return null;
    }

    /// <summary>
    ///     Confirm incoming action (i.e. Button click)
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    public async Task ConfirmAction(string message = "", bool showAlert = false, string urlToOpen = null)
    {
        await Device.ConfirmAction(UpdateData.CallbackQuery.Id, message, showAlert, urlToOpen);
    }

    public override async Task DeleteMessage()
    {
        try
        {
            await base.DeleteMessage(MessageId);
        }
        catch
        {
        }
    }
}
