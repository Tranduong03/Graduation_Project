using SportConnect.Application.DTOs.Admin;

namespace SportConnect.Application.Interfaces.Services;

public interface IAdminService
{
    Task<AdminDashboardStatsDto> GetDashboardStatsAsync();
    Task<(List<UserListItemDto> Items, int TotalCount)> GetAllUsersAsync(string? search, int page, int pageSize);
    Task<(List<AdminVenueListItemDto> Items, int TotalCount)> GetAllVenuesAsync(
        string? search, string? status, int page, int pageSize);
    Task<AdminVenueDetailDto> GetVenueDetailAsync(Guid venueId);
    Task<string> ToggleVenueStatusAsync(Guid venueId);
    Task<AdminVenueStatusResultDto> UpdateVenueStatusAsync(Guid venueId, Guid adminId, UpdateVenueStatusDto dto);
    Task<List<OwnerRequestDto>> GetOwnerRequestsAsync(string? statusFilter);
    Task<OwnerRequestDetailDto?> GetOwnerRequestDetailAsync(Guid userId);
    Task<bool> ApproveOwnerAsync(Guid userId);
    Task<bool> ApproveOwnerAsync(Guid userId, Guid adminId);
    Task<bool> RejectOwnerAsync(Guid userId, string reason);
    Task<bool> RejectOwnerAsync(Guid userId, string reason, Guid adminId);
    Task<bool> ToggleUserStatusAsync(Guid userId);
    Task<bool> UpdateUserRolesAsync(Guid userId, List<string> roleNames);
    Task<List<RoleDto>> GetRolesAsync();
}
