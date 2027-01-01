using System.Text.RegularExpressions;

namespace SportConnect.Core.Constants;

public static partial class SkillLevelScale
{
    public const string Newbie = "NEWBIE";
    public const string Weak = "YẾU";
    public const string BelowAverage = "TB YẾU";
    public const string Average = "TB";
    public const string AveragePlus = "TB+";
    public const string AboveAverage = "TB Khá";
    public const string Good = "Khá";

    public static readonly IReadOnlyList<string> OrderedLevels =
    [
        Newbie,
        Weak,
        BelowAverage,
        Average,
        AveragePlus,
        AboveAverage,
        Good
    ];

    private static readonly Dictionary<string, string> NormalizedLookup = new(StringComparer.OrdinalIgnoreCase)
    {
        ["NEWBIE"] = Newbie,
        ["MỚI CHƠI"] = Newbie,
        ["MOI CHOI"] = Newbie,
        ["YẾU"] = Weak,
        ["YEU"] = Weak,
        ["TB YẾU"] = BelowAverage,
        ["TB YEU"] = BelowAverage,
        ["TB-"] = BelowAverage,
        ["TB"] = Average,
        ["TRUNG BÌNH"] = Average,
        ["TRUNG BINH"] = Average,
        ["TB+"] = AveragePlus,
        ["TB KHÁ"] = AboveAverage,
        ["TB KHA"] = AboveAverage,
        ["KHÁ"] = Good,
        ["KHA"] = Good
    };

    public static string? NormalizeSingle(string? rawLevel)
    {
        if (string.IsNullOrWhiteSpace(rawLevel))
        {
            return null;
        }

        var collapsed = MultiSpaceRegex().Replace(rawLevel.Trim(), " ");
        return NormalizedLookup.TryGetValue(collapsed, out var canonical) ? canonical : null;
    }

    public static IReadOnlyList<string> ParseAllowedLevels(string? csvOrList)
    {
        if (string.IsNullOrWhiteSpace(csvOrList))
        {
            return Array.Empty<string>();
        }

        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var segments = csvOrList.Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawSegment in segments)
        {
            var segment = rawSegment.Trim();
            var colonIdx = segment.IndexOf(':');
            if (colonIdx >= 0 && colonIdx + 1 < segment.Length)
            {
                segment = segment[(colonIdx + 1)..].Trim();
            }

            var canonical = NormalizeSingle(segment);
            if (canonical != null && seen.Add(canonical))
            {
                found.Add(canonical);
            }
        }

        return found;
    }

    public static bool IsLevelAllowed(string? userLevel, string? allowedLevelsCsv)
    {
        var normalizedUser = NormalizeSingle(userLevel);
        if (normalizedUser == null)
        {
            return false;
        }

        var allowed = ParseAllowedLevels(allowedLevelsCsv);
        return allowed.Any(level => string.Equals(level, normalizedUser, StringComparison.OrdinalIgnoreCase));
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();
}
