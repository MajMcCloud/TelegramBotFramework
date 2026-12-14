using System;
using System.IO;
using System.Text.Json;
using TelegramBotBase.Args;
using TelegramBotBase.Base;
using TelegramBotBase.Form;
using TelegramBotBase.Interfaces;
using TelegramBotBase.States.Converter;

namespace TelegramBotBase.States;

/// <summary>
///     Stores session state in JSON. Existing SimpleJSON files keep their original format when saved.
/// </summary>
public class JsonStateMachine : IStateMachine
{
    private static readonly JsonSerializerOptions TypedJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonTypeConverter() }
    };

    internal static readonly JsonSerializerOptions SimpleJsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new DictionaryObjectJsonConverter(), new JsonTypeConverter() }
    };

    /// <summary>
    ///     Will initialize the state machine.
    /// </summary>
    /// <param name="file">Path of the file and name where to save the session details.</param>
    /// <param name="fallbackStateForm">
    ///     Type of Form which will be saved instead of Form which has
    ///     <seealso cref="Attributes.IgnoreState" /> attribute declared. Needs to be subclass of
    ///     <seealso cref="Form.FormBase" />.
    /// </param>
    /// <param name="overwrite">Declares of the file could be overwritten.</param>
    public JsonStateMachine(string file, Type fallbackStateForm = null, bool overwrite = true)
    {
        FallbackStateForm = fallbackStateForm;

        if (FallbackStateForm != null && !FallbackStateForm.IsSubclassOf(typeof(FormBase)))
        {
            throw new ArgumentException($"{nameof(FallbackStateForm)} is not a subclass of {nameof(FormBase)}");
        }

        FilePath = file ?? throw new ArgumentNullException(nameof(file));
        Overwrite = overwrite;
    }

    public string FilePath { get; set; }

    public bool Overwrite { get; set; }

    public Type FallbackStateForm { get; }

    public StateContainer LoadFormStates()
    {
        using var document = ReadStateFile(FilePath);
        if (document == null)
        {
            return new StateContainer();
        }

        var root = document.RootElement;
        var states = UsesSimpleJson(root)
            ? JsonSerializer.Deserialize<StateContainer>(root.GetRawText(), SimpleJsonOptions)
            : JsonSerializer.Deserialize<object>(root.GetRawText(), TypedJsonOptions) as StateContainer;

        return states?.States == null
            ? throw new JsonException("The state file does not contain a session list.")
            : states;
    }

    public void SaveFormStates(SaveStatesEventArgs e)
    {
        var path = Path.GetFullPath(FilePath);
        using var document = ReadStateFile(path);
        if (document != null && !Overwrite)
        {
            throw new IOException("The session state file already exists.");
        }

        if (e.States?.States == null)
        {
            throw new ArgumentException("Session states must contain a session list.", nameof(e));
        }

        var simpleJson = document != null && UsesSimpleJson(document.RootElement);
        var content = simpleJson
            ? JsonSerializer.SerializeToUtf8Bytes(e.States, SimpleJsonOptions)
            : JsonSerializer.SerializeToUtf8Bytes<object>(e.States, TypedJsonOptions);

        var temporaryPath = Path.Combine(Path.GetDirectoryName(path), $".telegrambotbase-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(content, 0, content.Length);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, Overwrite);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static JsonDocument ReadStateFile(string path)
    {
        try
        {
            return JsonDocument.Parse(File.ReadAllText(path));
        }
        catch (IOException error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    private static bool UsesSimpleJson(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(nameof(StateContainer.States), out var states))
        {
            if (!root.TryGetProperty("$type", out var type) && states.ValueKind == JsonValueKind.Array)
            {
                return true;
            }

            if (type.ValueKind == JsonValueKind.String && Type.GetType(type.GetString()) == typeof(StateContainer)
                && states.ValueKind == JsonValueKind.Object)
            {
                return false;
            }
        }

        throw new JsonException("The state file does not contain a TelegramBotBase session container.");
    }
}
