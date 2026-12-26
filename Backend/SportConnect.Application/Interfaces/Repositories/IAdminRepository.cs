using SportConnect.Application.DTOs.Admin;
using SportConnect.Core.Entities;

namespace SportConnect.Application.Interfaces.Repositories;

public interface IAdminRepository
{
    Task<(List<User> Items, int TotalCount)> GetUsersPagedAsync(string? search, int page, int pageSize);
    Task<List<OwnerProfile>> GetCompletedOwnerProfilesAsync(string? statusFilter);
    Task<List<Venue>> GetVenuesByOwnerIdsAsync(IEnumerable<Guid> ownerIds);
    Task<OwnerProfile?> GetOwnerProfileWithUserAsync(Guid userId);
    Task<Venue?> GetVenueByOwnerIdAsync(Guid ownerId, string? status = null);
    Task<Venue?> GetVenueByIdAsync(Guid venueId);
    Task<List<Booking>> GetUpcomingActiveBookingsForVenueAsync(Guid venueId, DateTime vnNow);
    Task<AdminVenueDetailDto?> GetVenueDetailByIdAsync(Guid venueId);
    Task<(List<AdminVenueListItemDto> Items, int TotalCount)> GetVenuesPagedAsync(
        string? search, string? status, int page, int pageSize);
    Task<AdminDashboardStatsDto> GetDashboardStatsAsync(DateTime vnNow);
    Task<bool> HasVenueImagesAsync(Guid venueId);
    Task<List<string>> GetVenueImageUrlsAsync(Guid venueId);
    Task AddVenueImagesAsync(IEnumerable<VenueImage> images);
    Task<User?> GetUserByIdAsync(Guid userId, bool includeRoles = false);
    Task<List<Role>> GetAllRolesAsync();
    Task<Role?> GetRoleByNameAsync(string roleName);
    Task AddRoleAsync(Role role);
    Task<bool> UserHasRoleAsync(Guid userId, Guid roleId);
    Task AddUserRoleAsync(UserRole userRole);
    Task RemoveUserRolesAsync(IEnumerable<UserRole> userRoles);
    Task SaveChangesAsync();
}
