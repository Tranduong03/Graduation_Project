namespace SportConnect.Application.DTOs.Admin;

public class UpdateVenueStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public class AdminVenueStatusResultDto
{
    public Guid VenueId { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool AllowOnlineBooking { get; set; }
    public string? SuspendReason { get; set; }
    public int AffectedUpcomingBookingsCount { get; set; }
}
