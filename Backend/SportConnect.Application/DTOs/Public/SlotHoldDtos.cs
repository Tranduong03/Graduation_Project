namespace SportConnect.Application.DTOs.Public;

public class SlotRangeDto
{
    public Guid CourtId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}

public class CreateSlotHoldDto
{
    public Guid VenueId { get; set; }
    public List<SlotRangeDto> Slots { get; set; } = new();
}

public class ReleaseSlotHoldDto
{
    public Guid VenueId { get; set; }
    public List<SlotRangeDto>? Slots { get; set; }
}

public class SlotHoldResultDto
{
    public Guid VenueId { get; set; }
    public DateTime HoldExpiresAt { get; set; }
    public int HoldDurationSeconds { get; set; }
    public List<SlotRangeDto> Slots { get; set; } = new();
}

public class ConfirmBookingPaymentDto
{
    public string? ReceiptUrl { get; set; }
}

public class SlotAvailabilityEventDto
{
    public Guid VenueId { get; set; }
    public string Date { get; set; } = string.Empty; // yyyy-MM-dd
    public Guid CourtId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public Guid? UserId { get; set; }
    public DateTime? HoldExpiresAt { get; set; }
    /// <summary>
    /// HELD | RELEASED | BOOKED | CANCELLED
    /// </summary>
    public string EventType { get; set; } = string.Empty;
}
