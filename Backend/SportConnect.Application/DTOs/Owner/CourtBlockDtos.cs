namespace SportConnect.Application.DTOs.Owner;

public class CourtBlockDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public Guid? CourtId { get; set; }
    public string CourtName { get; set; } = "Toàn bộ cơ sở";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string BlockType { get; set; } = "MAINTENANCE";
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateCourtBlockDto
{
    public Guid? CourtId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string BlockType { get; set; } = "MAINTENANCE";
    public string? Reason { get; set; }
}

public class UpdateOnlineBookingSettingDto
{
    public bool AllowOnlineBooking { get; set; }
    public string? ZaloContact { get; set; }
}
