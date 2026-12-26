namespace SportConnect.Core.Constants;

public static class MatchApprovalModes
{
    public const string Manual = "MANUAL";
    public const string AutoAll = "AUTO_ALL";
    public const string AutoCriteria = "AUTO_CRITERIA";

    public static bool IsValid(string? mode) =>
        !string.IsNullOrWhiteSpace(mode) &&
        (string.Equals(mode, Manual, StringComparison.OrdinalIgnoreCase) ||
         string.Equals(mode, AutoAll, StringComparison.OrdinalIgnoreCase) ||
         string.Equals(mode, AutoCriteria, StringComparison.OrdinalIgnoreCase));
}
