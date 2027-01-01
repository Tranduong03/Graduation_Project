namespace SportConnect.Core.Constants;

public static class ReportConstants
{
    public const string CategoryFraud = "FRAUD";
    public const string CategoryUnfairCancel = "UNFAIR_CANCEL";
    public const string CategoryFakeVenue = "FAKE_VENUE";
    public const string CategoryQuality = "QUALITY";
    public const string CategoryGeneralFeedback = "GENERAL_FEEDBACK";
    public const string CategoryOther = "OTHER";

    public const string StatusOpen = "OPEN";
    public const string StatusInvestigating = "INVESTIGATING";
    public const string StatusResolved = "RESOLVED";
    public const string StatusDismissed = "DISMISSED";

    private static readonly HashSet<string> ValidCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        CategoryFraud,
        CategoryUnfairCancel,
        CategoryFakeVenue,
        CategoryQuality,
        CategoryGeneralFeedback,
        CategoryOther
    };

    private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        StatusOpen,
        StatusInvestigating,
        StatusResolved,
        StatusDismissed
    };

    public static bool IsValidCategory(string? category) =>
        !string.IsNullOrWhiteSpace(category) && ValidCategories.Contains(category.Trim());

    public static bool IsValidStatus(string? status) =>
        !string.IsNullOrWhiteSpace(status) && ValidStatuses.Contains(status.Trim());
}
