namespace SportConnect.Application.DTOs.Admin;

public class CreateVenueReportDto
{
    public Guid? VenueId { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? MatchId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string>? EvidenceUrls { get; set; }
}

public class ResolveVenueReportDto
{
    public string Status { get; set; } = string.Empty;
    public string? AdminNote { get; set; }
}

public class VenueReportDto
{
    public Guid Id { get; set; }
    public Guid ReporterId { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public string? ReporterEmail { get; set; }
    public Guid? VenueId { get; set; }
    public string? VenueName { get; set; }
    public string? VenueStatus { get; set; }
    public Guid? BookingId { get; set; }
    public Guid? MatchId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> EvidenceUrls { get; set; } = [];
    public string Status { get; set; } = string.Empty;
    public string? AdminNote { get; set; }
    public Guid? ResolvedByAdminId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
