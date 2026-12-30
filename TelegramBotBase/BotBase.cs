using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using TelegramBotBase.Args;
using TelegramBotBase.Base;
using TelegramBotBase.Commands;
using TelegramBotBase.Enums;
using TelegramBotBase.Exceptions;
using TelegramBotBase.Interfaces;
using TelegramBotBase.RequestDispatchers;
using TelegramBotBase.Sessions;
using Console = TelegramBotBase.Tools.Console;

namespace TelegramBotBase;

/// <summary>
///     Bot base class for full Device/Context and message handling
/// </summary>
/// <typeparam name="T"></typeparam>
public sealed class BotBase
{
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private readonly WebhookReceiver _webhook;
    private bool _started;

    internal BotBase(string apiKey, MessageClient client, WebhookReceiver webhook = null)
    {
        ApiKey = apiKey;
        Client = client;
        _webhook = webhook;

        SystemSettings = new Dictionary<ESettings, uint>();

        SetSetting(ESettings.NavigationMaximum, 10);
        SetSetting(ESettings.LogAllMessages, false);
        SetSetting(ESettings.SkipAllMessages, false);
        SetSetting(ESettings.SaveSessionsOnConsoleExit, false);
        SetSetting(ESettings.HandleRelationChanges, true);

        BotCommandScopes = new List<BotCommandScopeGroup>();

        Sessions = new SessionManager(this);
    }

    public MessageClient Client { get; }

    /// <summary>
    ///     Your TelegramBot APIKey
    /// </summary>
    public string ApiKey { get; }

    /// <summary>
    ///     List of all running/active sessions
    /// </summary>
    public SessionManager Sessions { get; }

    /// <summary>
    ///     Contains System commands which will be available at everytime and didnt get passed to forms, i.e. /start
    /// </summary>
    public List<BotCommandScopeGroup> BotCommandScopes { get; internal set; }


    /// <summary>
    ///     Enable the SessionState (you need to implement on call forms the IStateForm interface)
    /// </summary>
    public IStateMachine StateMachine { get; internal set; }

    /// <summary>
    ///     Offers functionality to manage the creation process of the start form.
    /// </summary>
    public IFormFactory FormFactory { get; internal set; }

    /// <summary>
    ///     Contains the message loop factory, which cares about "message-management."
    /// </summary>
    public IMessageLoopFactory MessageLoopFactory { get; internal set; }

    public IRequestDispatcher RequestDispatcher { get; internal set; }

    /// <summary>
    ///     Limits for the sessions kept in memory (idle timeout, maximum count). <c>null</c> (default) keeps all sessions
    ///     forever. Configure it with <c>IBotBaseBuilder.WithSessionLimits</c>.
    /// </summary>
    public SessionLimits SessionLimits { get; internal set; }
    
    /// <summary>
    ///     All internal used settings.
    /// </summary>
    public Dictionary<ESettings, uint> SystemSettings { get; }


    /// <summary>
    ///     Starts the bot and begins receiving updates.
    /// </summary>
    public Task Start()
    {
        return Start(CancellationToken.None);
    }

    /// <summary>
    ///     Starts the bot and waits for Telegram to register the webhook when webhook mode is configured.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait to start and the webhook registration request.</param>
    public Task Start(CancellationToken cancellationToken)
    {
        return StartAsync(cancellationToken, useEmbeddedListener: true);
    }

    internal async Task StartAsync(CancellationToken cancellationToken, bool useEmbeddedListener)
    {
        if (Client == null)
        {
            return;
        }

        await _lifecycle.WaitAsync(cancellationToken);
        try
        {
            if (_started)
            {
                return;
            }

            Client.MessageLoop += Client_MessageLoop;
            try
            {
                await Sessions.LoadSessionStatesOnStart();
                cancellationToken.ThrowIfCancellationRequested();

                if (GetSetting(ESettings.SaveSessionsOnConsoleExit, false))
                {
                    Console.SetHandler(() => { Sessions.SaveSessionStates().GetAwaiter().GetResult(); });
                }

                Sessions.StartSweeper();
                if (_webhook == null)
                {
                    Client.StartReceiving();
                }
                else
                {
                    await _webhook.Start(Client, cancellationToken, useEmbeddedListener);
                }

                _started = true;
            }
            catch
            {
                Client.MessageLoop -= Client_MessageLoop;
                await Sessions.StopSweeper();
                throw;
            }
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>
    ///     The path of the public webhook URL, without its query string, or null when polling.
    /// </summary>
    public string WebhookPath => _webhook?.Path;

    /// <summary>
    ///     The local HTTP listener address, or null for polling or a custom HTTP host.
    /// </summary>
    public string WebhookListenUrl => _webhook?.ListenUrl;

    /// <summary>
    ///     Checks whether the supplied X-Telegram-Bot-Api-Secret-Token header value matches the configured secret.
    ///     The HTTP host should reject requests with a missing header or multiple header values.
    /// </summary>
    public bool IsValidWebhookSecret(string secretToken)
    {
        return _webhook?.IsValidSecret(secretToken) == true;
    }

    /// <summary>
    ///     Validates the secret and reads a Telegram JSON update from a custom HTTP host.
    ///     The caller owns the stream and must reject duplicate secret headers.
    /// </summary>
    /// <returns>The HTTP status to send to Telegram.</returns>
    public Task<HttpStatusCode> HandleWebhookAsync(string secretToken, Stream requestBody,
                                                   CancellationToken cancellationToken = default)
    {
        return HandleWebhookAsync(secretToken, requestBody, "application/json", cancellationToken);
    }

    /// <summary>
    ///     Handles a webhook request and checks the content type supplied by the HTTP host.
    ///     Pass null for a missing or repeated secret header.
    /// </summary>
    /// <returns>The HTTP status to send to Telegram.</returns>
    public Task<HttpStatusCode> HandleWebhookAsync(string secretToken, Stream requestBody, string contentType,
                                                   CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requestBody);
        if (_webhook == null)
        {
            throw new InvalidOperationException("The bot is not configured to receive webhook updates.");
        }

        return _webhook.HandleRequestAsync(Client, secretToken, requestBody, contentType, cancellationToken);
    }

    /// <summary>
    ///     Processes an authenticated webhook update through the bot's message loop. Updates for the same device
    ///     run one at a time. The HTTP host must authenticate the request before calling this method.
    /// </summary>
    /// <param name="update">The deserialized update from Telegram.</param>
    /// <param name="cancellationToken">Cancels a pending update before its handler starts.</param>
    /// <exception cref="InvalidOperationException">The bot is not running in webhook mode.</exception>
    public async Task HandleUpdateAsync(Update update, CancellationToken cancellationToken = default)
    {
        if (update == null)
        {
            throw new ArgumentNullException(nameof(update));
        }

        if (_webhook == null)
        {
            throw new InvalidOperationException("The bot is not configured to receive webhook updates.");
        }

        await _webhook.HandleUpdateAsync(Client, update, cancellationToken);
    }


    internal async Task Client_MessageLoop(object sender, UpdateResult e)
    {
        IDeviceSession ds = null;
        try
        {
            var acquired = (await Sessions.AcquireSession(e.DeviceId, true)).Value;
            ds = acquired.Session;

            if (acquired.Created)
            {
                ds.LastMessage = e.Message;

                // A restored (previously evicted) session continues, it doesn't begin.
                if (!acquired.Restored)
                {
                    OnSessionBegins(new SessionBeginEventArgs(e.DeviceId, ds));
                }
            }

            ds.LastAction = Sessions.UtcNow();

            e.Device = ds;

            var mr = new MessageResult(e.RawData);
            mr.Device = ds;

            //Check if user blocked or unblocked the bot
            if (e.RawData.Type == UpdateType.MyChatMember && GetSetting(Enums.ESettings.HandleRelationChanges, true)
                && e?.RawData?.MyChatMember?.NewChatMember is not null)
            {
                OnBotRelationChanged(new BotRelationChangedEventArgs(ds, e, mr));
                return;
            }

            var i = 0;

            //Should formulars get navigated (allow maximum of 10, to dont get loops)
            do
            {
                i++;

                //Reset navigation
                ds.FormSwitched = false;

                await MessageLoopFactory.MessageLoop(this, ds, e, mr);

                mr.IsFirstHandler = false;
            } while (ds.FormSwitched && i < GetSetting(ESettings.NavigationMaximum, 10));
        }
        catch (InvalidServiceProviderConfiguration ex)
        {
            OnException(new SystemExceptionEventArgs(e.Message?.Text, e.DeviceId, ds ?? Sessions.GetSession(e.DeviceId), ex));

            throw;
        }
        catch (Exception ex)
        {
            OnException(new SystemExceptionEventArgs(e.Message?.Text, e.DeviceId, ds ?? Sessions.GetSession(e.DeviceId), ex));
            if (_webhook != null)
            {
                throw;
            }
        }
        finally
        {
            if (ds != null)
            {
                await Sessions.ReleaseSession(ds);
            }
        }
    }


    /// <summary>
    ///     Stops receiving updates, drains admitted webhook updates and saves session state.
    /// </summary>
    public async Task Stop()
    {
        if (Client == null)
        {
            return;
        }

        await _lifecycle.WaitAsync();
        try
        {
            if (_webhook != null)
            {
                if (!_started)
                {
                    return;
                }

                await _webhook.Drain();
            }

            _started = false;
            Client.MessageLoop -= Client_MessageLoop;
            try
            {
                if (_webhook == null)
                {
                    Client.StopReceiving();
                }
                else
                {
                    await _webhook.DeleteIfConfigured(Client);
                }
            }
            finally
            {
                await Sessions.StopSweeper();
                await Sessions.SaveSessionStates();
            }
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>
    ///     Send a message to all active Sessions.
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    public async Task SentToAll(string message)
    {
        if (Client == null)
        {
            return;
        }

        foreach (var deviceId in Sessions.SessionList.Keys)
        {
            await Client.TelegramClient.SendMessage(deviceId, message);
        }
    }


    /// <summary>
    ///     This will invoke the full message loop for the device even when no "userevent" like message or action has been
    ///     raised.
    /// </summary>
    /// <param name="deviceId">Contains the device/chat id of the device to update.</param>
    public async Task InvokeMessageLoop(long deviceId)
    {
        var mr = new MessageResult(new Update
        {
            Message = new Message()
        });

        await InvokeMessageLoop(deviceId, mr);
    }

    /// <summary>
    ///     This will invoke the full message loop for the device even when no "userevent" like message or action has been
    ///     raised. An evicted session gets restored from its saved state first. Does nothing if the device has no session.
    /// </summary>
    /// <param name="deviceId">Contains the device/chat id of the device to update.</param>
    /// <param name="e"></param>
    public async Task InvokeMessageLoop(long deviceId, MessageResult e)
    {
        IDeviceSession ds = null;
        try
        {
            ds = (await Sessions.AcquireSession(deviceId, false))?.Session;
            if (ds == null)
            {
                return;
            }

            e.Device = ds;

            await MessageLoopFactory.MessageLoop(this, ds, new UpdateResult(e.UpdateData, ds), e);
        }
        catch (Exception ex)
        {
            OnException(new SystemExceptionEventArgs(e.Message?.Text, deviceId, ds ?? Sessions.GetSession(deviceId), ex));
        }
        finally
        {
            if (ds != null)
            {
                await Sessions.ReleaseSession(ds);
            }
        }
    }



    /// <summary>
    /// Returns a list of all bot commands in all configured scopes.
    /// </summary>
    /// <returns></returns>
    public async Task<List<BotCommandScopeGroup>> GetBotCommands()
    {
        var languages = BotCommandScopes.Select(a => a.Language).Distinct().ToArray();

        return await GetBotCommands(languages);
    }

    /// <summary>
    ///    Returns a list of all bot commands in all configured scopes and given languages. 
    ///    
    /// </summary>
    /// <remarks>Can take time, because it will request all scopes and languages from the botfather!</remarks>
    /// <returns></returns>
    public async Task<List<BotCommandScopeGroup>> GetAllBotCommands()
    {
        List<BotCommandScopeGroup> scopes = new List<BotCommandScopeGroup>();

        foreach (var scope in new BotCommandScope[] { BotCommandScope.Default(), BotCommandScope.AllPrivateChats(), BotCommandScope.AllChatAdministrators(), BotCommandScope.AllGroupChats() })
        {
            var result = await RequestDispatcher.GetMyCommands(scope);
            scopes.Add(new BotCommandScopeGroup(scope, result, null));
        }


        foreach (var session in Sessions.SessionList)
        {
            var result = await RequestDispatcher.GetMyCommands(BotCommandScope.Chat(session.Key));
            scopes.Add(new BotCommandScopeGroup(BotCommandScope.Chat(session.Key), result, null));
        }


        return scopes;
    }

    /// <summary>
    /// Returns a list of all bot commands in all configured scopes and given languages.
    /// </summary>
    /// <param name="additional_languages"></param>
    /// <returns></returns>
    public async Task<List<BotCommandScopeGroup>> GetBotCommands(params string[] additional_languages)
    {
        List<BotCommandScopeGroup> scopes = new List<BotCommandScopeGroup>();

        foreach (var bs in BotCommandScopes)
        {
            foreach(var lang in additional_languages)
            {
                var commands = await Client.GetBotCommands(bs.Scope, lang);
                scopes.Add(new BotCommandScopeGroup(bs.Scope, commands, lang));
            }

        }
        return scopes;
    }

    /// <summary>
    ///     This method will update all local created bot commands to the botfather.
    /// </summary>
    public async Task UploadBotCommands()
    {
        foreach (var bs in BotCommandScopes)
        {
            if (bs.Remove)
            {
                await Client.DeleteBotCommands(bs.Scope, bs.Language);
                continue;
            }

            await Client.SetBotCommands(bs.Commands, bs.Scope, bs.Language);
        }

        BotCommandScopes = BotCommandScopes.Where(a => !a.Remove).ToList();
    }

    /// <summary>
    ///     Searching if parameter is a known command in all configured BotCommandScopes.
    /// </summary>
    /// <param name="command"></param>
    /// <returns></returns>
    public bool IsKnownBotCommand(string command)
    {
        foreach (var scope in BotCommandScopes)
        {
            if (scope.HasCommand(command))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Could set a variety of settings to improve the bot handling.
    /// </summary>
    /// <param name="set"></param>
    /// <param name="value"></param>
    public void SetSetting(ESettings set, uint value)
    {
        SystemSettings[set] = value;
    }

    /// <summary>
    ///     Could set a variety of settings to improve the bot handling.
    /// </summary>
    /// <param name="set"></param>
    /// <param name="value"></param>
    public void SetSetting(ESettings set, bool value)
    {
        SystemSettings[set] = value ? 1u : 0u;
    }

    /// <summary>
    ///     Could get the current value of a setting
    /// </summary>
    /// <param name="set"></param>
    /// <param name="defaultValue"></param>
    /// <returns></returns>
    public uint GetSetting(ESettings set, uint defaultValue)
    {
        if (!SystemSettings.ContainsKey(set))
        {
            return defaultValue;
        }

        return SystemSettings[set];
    }

    /// <summary>
    ///     Could get the current value of a setting
    /// </summary>
    /// <param name="set"></param>
    /// <param name="defaultValue"></param>
    /// <returns></returns>
    public bool GetSetting(ESettings set, bool defaultValue)
    {
        if (!SystemSettings.ContainsKey(set))
        {
            return defaultValue;
        }

        return SystemSettings[set] != 0u;
    }


    #region "Events"

    private readonly EventHandlerList _events = new();

    private static readonly object EvSessionBegins = new();

    private static readonly object EvSessionEnds = new();

    private static readonly object EvMessage = new();

    public delegate Task BotCommandEventHandler(object sender, BotCommandEventArgs e);

    private static readonly object EvException = new();

    private static readonly object EvUnhandledCall = new();

    private static readonly object EvOnBotRelationChanged = new();


    /// <summary>
    ///     Will be called if a session/context gets started
    /// </summary>
    public event EventHandler<SessionBeginEventArgs> SessionBegins
    {
        add => _events.AddHandler(EvSessionBegins, value);
        remove => _events.RemoveHandler(EvSessionBegins, value);
    }

    public void OnSessionBegins(SessionBeginEventArgs e)
    {
        (_events[EvSessionBegins] as EventHandler<SessionBeginEventArgs>)?.Invoke(this, e);
    }

    /// <summary>
    ///     Will be called if a session/context gets ended, either manually (<see cref="SessionManager.EndSessionAsync" />)
    ///     or by eviction (idle timeout / capacity, see <see cref="SessionLimits" />).
    ///     The session is already removed from the session list, but its forms are not disposed yet.
    /// </summary>
    public event EventHandler<SessionEndEventArgs> SessionEnds
    {
        add => _events.AddHandler(EvSessionEnds, value);
        remove => _events.RemoveHandler(EvSessionEnds, value);
    }

    public void OnSessionEnds(SessionEndEventArgs e)
    {
        (_events[EvSessionEnds] as EventHandler<SessionEndEventArgs>)?.Invoke(this, e);
    }

    /// <summary>
    ///     Will be called on incoming message
    /// </summary>
    public event EventHandler<MessageIncomeEventArgs> Message
    {
        add => _events.AddHandler(EvMessage, value);
        remove => _events.RemoveHandler(EvMessage, value);
    }

    public void OnMessage(MessageIncomeEventArgs e)
    {
        (_events[EvMessage] as EventHandler<MessageIncomeEventArgs>)?.Invoke(this, e);
    }

    /// <summary>
    ///     Will be called if a bot command gets raised
    /// </summary>
    public event BotCommandEventHandler BotCommand;


    public async Task OnBotCommand(BotCommandEventArgs e)
    {
        if (BotCommand != null)
        {
            await BotCommand(this, e);
        }
    }

    /// <summary>
    ///     Will be called on an inner exception
    /// </summary>
    public event EventHandler<SystemExceptionEventArgs> Exception
    {
        add => _events.AddHandler(EvException, value);
        remove => _events.RemoveHandler(EvException, value);
    }

    public void OnException(SystemExceptionEventArgs e)
    {
        (_events[EvException] as EventHandler<SystemExceptionEventArgs>)?.Invoke(this, e);
    }

    /// <summary>
    ///     Will be called if no form handled this call
    /// </summary>
    public event EventHandler<UnhandledCallEventArgs> UnhandledCall
    {
        add => _events.AddHandler(EvUnhandledCall, value);
        remove => _events.RemoveHandler(EvUnhandledCall, value);
    }

    public void OnUnhandledCall(UnhandledCallEventArgs e)
    {
        (_events[EvUnhandledCall] as EventHandler<UnhandledCallEventArgs>)?.Invoke(this, e);
    }


    /// <summary>
    ///     Will be called if the relation between the bot and the user has changed.
    /// </summary>
    public event EventHandler<BotRelationChangedEventArgs> BotRelationChanged
    {
        add => _events.AddHandler(EvOnBotRelationChanged, value);
        remove => _events.RemoveHandler(EvOnBotRelationChanged, value);
    }

    public void OnBotRelationChanged(BotRelationChangedEventArgs e)
    {
        (_events[EvOnBotRelationChanged] as EventHandler<BotRelationChangedEventArgs>)?.Invoke(this, e);
    }


    #endregion
}
