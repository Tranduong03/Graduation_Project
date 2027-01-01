namespace SportConnect.Application.DTOs.Admin;

public class AdminVenueListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? ContactPhone { get; set; }
    public string? Description { get; set; }
    public Guid OwnerId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool AllowOnlineBooking { get; set; } = true;
    public string? SuspendReason { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public Guid? ReviewedByAdminId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string OperatingStartHour { get; set; } = string.Empty;
    public string OperatingEndHour { get; set; } = string.Empty;
    public List<string> SportTypes { get; set; } = [];
    public int VenueScale { get; set; }
    public int CourtCount { get; set; }
    public decimal MinPrice { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminVenueCourtItemDto
{
    public Guid Id { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public string SportType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class AdminVenuePriceRuleItemDto
{
    public int? DayOfWeek { get; set; }
    public string StartHour { get; set; } = string.Empty;
    public string EndHour { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string SportType { get; set; } = string.Empty;
}

public class AdminVenueDetailDto : AdminVenueListItemDto
{
    public string? BankQrUrl { get; set; }
    public List<string> GalleryImages { get; set; } = [];
    public List<AdminVenueCourtItemDto> Courts { get; set; } = [];
    public List<AdminVenuePriceRuleItemDto> PriceRules { get; set; } = [];
}
