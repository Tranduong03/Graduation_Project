namespace SportConnect.Core.Entities;

public class CourtBlock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VenueId { get; set; }
    public Guid? CourtId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string BlockType { get; set; } = "MAINTENANCE";
    public string? Reason { get; set; }
    public Guid CreatedByOwnerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Venue Venue { get; set; } = null!;
    public Court? Court { get; set; }
}
