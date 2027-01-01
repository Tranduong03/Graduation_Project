namespace SportConnect.Application.DTOs.Admin;

public class AdminBookingItemDto
{
    public Guid Id { get; set; }
    public int OrderNumber { get; set; }
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public Guid CourtId { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public Guid? BookerId { get; set; }
    public string BookerName { get; set; } = string.Empty;
    public string? BookerPhone { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ReceiptUrl { get; set; }
    public string? CancelReason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminMatchItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public Guid HostId { get; set; }
    public string HostName { get; set; } = string.Empty;
    public string? SportType { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int CurrentPlayers { get; set; }
    public int MaxPlayers { get; set; }
    public decimal FeePerPlayer { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AdminTeamItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? SportType { get; set; }
    public string? SkillLevel { get; set; }
    public string? Location { get; set; }
    public Guid CreatorId { get; set; }
    public string CreatorName { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AdminReviewItemDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public Guid BookingId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}
