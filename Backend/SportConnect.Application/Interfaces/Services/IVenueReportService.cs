using SportConnect.Application.DTOs.Admin;

namespace SportConnect.Application.Interfaces.Services;

public interface IVenueReportService
{
    Task<VenueReportDto> CreateReportAsync(Guid reporterId, CreateVenueReportDto dto);
    Task<List<VenueReportDto>> GetMyReportsAsync(Guid reporterId);
    Task<(List<VenueReportDto> Items, int TotalCount)> GetReportsPagedAsync(
        string? status,
        string? category,
        Guid? venueId,
        int page,
        int pageSize);
    Task<VenueReportDto> ResolveReportAsync(Guid reportId, Guid adminId, ResolveVenueReportDto dto);
}
