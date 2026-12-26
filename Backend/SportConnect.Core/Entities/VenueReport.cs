using SportConnect.Core.Constants;

namespace SportConnect.Core.Entities;

public class VenueReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReporterId { get; set; }
    public Guid? VenueId { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? MatchId { get; set; }
    public string Category { get; set; } = ReportConstants.CategoryOther;
    public string Description { get; set; } = string.Empty;
    public string? EvidenceUrlsJson { get; set; }
    public string Status { get; set; } = ReportConstants.StatusOpen;
    public string? AdminNote { get; set; }
    public Guid? ResolvedByAdminId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    public User Reporter { get; set; } = null!;
    public Venue? Venue { get; set; }
    public Booking? Booking { get; set; }
    public Match? Match { get; set; }
}
