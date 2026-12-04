namespace SportConnect.Core.Constants;

public static class MatchStatuses
{
    public const string Open = "OPEN";
    public const string Full = "FULL";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";

    public const string PlayerPending = "PENDING";
    public const string PlayerApproved = "APPROVED";
    public const string PlayerRejected = "REJECTED";
    public const string PlayerAttended = "ATTENDED";
    public const string PlayerNoShow = "NO_SHOW";

    public const string GuestEmailDomain = "@sportconnect.guest";

    public static bool IsActiveParticipant(string? status) =>
        status is PlayerApproved or PlayerAttended or PlayerNoShow;

    public static bool ShouldNotifyOnMatchCancel(string? status) =>
        status is PlayerApproved or PlayerPending or PlayerAttended;

    public static bool IsValidAttendanceStatus(string? status) =>
        status is PlayerAttended or PlayerNoShow or PlayerApproved;

    public static bool IsGuestEmail(string? email) =>
        !string.IsNullOrEmpty(email) &&
        email.EndsWith(GuestEmailDomain, StringComparison.OrdinalIgnoreCase);
}
