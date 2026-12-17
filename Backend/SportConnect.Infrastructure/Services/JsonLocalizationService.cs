using System.Globalization;
using System.Text.Json;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.Infrastructure.Services;

public sealed class LocalizedMessageEntry
{
    public string Vi { get; set; } = string.Empty;
    public string En { get; set; } = string.Empty;
}

public class JsonLocalizationService : ILocalizationService
{
    private readonly Dictionary<string, LocalizedMessageEntry> _byKey;
    private readonly Dictionary<string, LocalizedMessageEntry> _byVi;
    private readonly Dictionary<string, LocalizedMessageEntry> _byEn;

    public JsonLocalizationService(string? filePath = null)
        : this(LoadEntries(filePath ?? Path.Combine(AppContext.BaseDirectory, "Localization", "messages.json")))
    {
    }

    public JsonLocalizationService(IReadOnlyDictionary<string, LocalizedMessageEntry> entries)
    {
        _byKey = new Dictionary<string, LocalizedMessageEntry>(StringComparer.OrdinalIgnoreCase);
        _byVi = new Dictionary<string, LocalizedMessageEntry>(StringComparer.Ordinal);
        _byEn = new Dictionary<string, LocalizedMessageEntry>(StringComparer.Ordinal);

        foreach (var (key, entry) in entries)
        {
            if (string.IsNullOrWhiteSpace(key) || entry is null)
            {
                continue;
            }

            _byKey[key] = entry;
            if (!string.IsNullOrEmpty(entry.Vi))
            {
                _byVi.TryAdd(entry.Vi, entry);
            }
            if (!string.IsNullOrEmpty(entry.En))
            {
                _byEn.TryAdd(entry.En, entry);
            }
        }
    }

    public string GetMessage(string keyOrMessage, string? language, string? fallback = null)
    {
        if (string.IsNullOrWhiteSpace(keyOrMessage))
        {
            return fallback ?? string.Empty;
        }

        var normalizedLanguage = language?.Trim();
        var isEnglish = !string.IsNullOrEmpty(normalizedLanguage) &&
                        normalizedLanguage.StartsWith("en", StringComparison.OrdinalIgnoreCase);

        if (_byKey.TryGetValue(keyOrMessage, out var entry) ||
            _byVi.TryGetValue(keyOrMessage, out entry) ||
            _byEn.TryGetValue(keyOrMessage, out entry))
        {
            var localized = isEnglish ? entry.En : entry.Vi;
            if (!string.IsNullOrEmpty(localized))
            {
                return localized;
            }
        }

        return fallback ?? keyOrMessage;
    }

    public string GetMessage(string keyOrMessage, string? language, string? fallback, params object?[] args)
    {
        var template = GetMessage(keyOrMessage, language, fallback);
        if (args == null || args.Length == 0)
        {
            return template;
        }

        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    private static Dictionary<string, LocalizedMessageEntry> LoadEntries(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Localization file not found at '{path}'.", path);
        }

        var json = File.ReadAllText(path);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<Dictionary<string, LocalizedMessageEntry>>(json, options)
               ?? new Dictionary<string, LocalizedMessageEntry>();
    }
}
