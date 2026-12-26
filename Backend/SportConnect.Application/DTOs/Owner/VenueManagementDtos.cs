using System;
using System.Collections.Generic;

namespace SportConnect.Application.DTOs.Owner;

public class VenueDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? OperatingStartHour { get; set; } // Send as string HH:mm
    public string? OperatingEndHour { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool AllowOnlineBooking { get; set; } = true;
    public string? ZaloContact { get; set; }
    public string? SuspendReason { get; set; }
    public int VenueScale { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactPhone2 { get; set; }
    public string? BankQrUrl { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNumber { get; set; }
    public string? BankAccountName { get; set; }
    public List<string> SportTypes { get; set; } = new();
    public List<VenueImageDto> Images { get; set; } = new();
}

public class VenueImageDto
{
    public Guid Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string ImageType { get; set; } = "Gallery";
}

public class UpdateVenueDto
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactPhone2 { get; set; }
    public string? BankQrUrl { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNumber { get; set; }
    public string? BankAccountName { get; set; }
    public string OperatingStartHour { get; set; } = "06:00";
    public string OperatingEndHour { get; set; } = "22:00";
    public bool? AllowOnlineBooking { get; set; }
    public string? ZaloContact { get; set; }
    public List<string> SportTypes { get; set; } = new();
}

public class AddVenueImageDto
{
    public string ImageUrl { get; set; } = string.Empty;
    public string ImageType { get; set; } = "Gallery";
}

public class CourtDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string SportType { get; set; } = string.Empty;
}

public class CreateCourtDto
{
    public string CourtName { get; set; } = string.Empty;
    public string Status { get; set; } = "AVAILABLE";
    public string SportType { get; set; } = string.Empty;
}

public class UpdateCourtDto
{
    public string CourtName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string SportType { get; set; } = string.Empty;
}

public class PriceRuleDto
{
    public Guid Id { get; set; }
    public int? DayOfWeek { get; set; }
    public string StartHour { get; set; } = string.Empty; // Format: "HH:mm"
    public string EndHour { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public string SportType { get; set; } = string.Empty;
}

public class UpsertPriceRuleDto
{
    public Guid? Id { get; set; }
    public int? DayOfWeek { get; set; }
    public string StartHour { get; set; } = string.Empty;
    public string EndHour { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public string SportType { get; set; } = string.Empty;
}
