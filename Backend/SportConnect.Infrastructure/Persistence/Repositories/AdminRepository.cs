using Microsoft.EntityFrameworkCore;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Application.Interfaces.Repositories;

namespace SportConnect.Infrastructure.Persistence.Repositories;

public class AdminRepository : IAdminRepository
{
    private readonly MyDbContext _context;

    public AdminRepository(MyDbContext context)
    {
        _context = context;
    }

    public async Task<(List<User> Items, int TotalCount)> GetUsersPagedAsync(
        string? search, int page, int pageSize)
    {
        var query = _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u =>
                u.Username.ToLower().Contains(s) ||
                u.Email.ToLower().Contains(s) ||
                (u.FullName != null && u.FullName.ToLower().Contains(s)) ||
                (u.Phone != null && u.Phone.Contains(s)));
        }

        var total = await query.CountAsync();

        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (users, total);
    }

    public async Task<List<OwnerProfile>> GetCompletedOwnerProfilesAsync(string? statusFilter)
    {
        var query = _context.OwnerProfiles
            .Include(op => op.User)
            .Where(op => op.OnboardingStatus == "Completed");

        if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
        {
            query = query.Where(op => op.VerificationStatus == statusFilter);
        }

        return await query
            .OrderByDescending(op => op.UpdatedAt)
            .ToListAsync();
    }

    public async Task<List<Venue>> GetVenuesByOwnerIdsAsync(IEnumerable<Guid> ownerIds)
    {
        var idList = ownerIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return new List<Venue>();
        }

        return await _context.Venues
            .Where(v => idList.Contains(v.OwnerId))
            .ToListAsync();
    }

    public async Task<OwnerProfile?> GetOwnerProfileWithUserAsync(Guid userId)
    {
        return await _context.OwnerProfiles
            .Include(op => op.User)
            .FirstOrDefaultAsync(op => op.UserId == userId);
    }

    public async Task<Venue?> GetVenueByOwnerIdAsync(Guid ownerId, string? status = null)
    {
        var query = _context.Venues.Where(v => v.OwnerId == ownerId);
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(v => v.Status == status);
        }

        return await query.FirstOrDefaultAsync();
    }

    public async Task<bool> HasVenueImagesAsync(Guid venueId)
    {
        return await _context.VenueImages.AnyAsync(vi => vi.VenueId == venueId);
    }

    public async Task<List<string>> GetVenueImageUrlsAsync(Guid venueId)
    {
        return await _context.VenueImages
            .Where(vi => vi.VenueId == venueId)
            .Select(vi => vi.ImageUrl)
            .ToListAsync();
    }

    public Task AddVenueImagesAsync(IEnumerable<VenueImage> images)
    {
        _context.VenueImages.AddRange(images);
        return Task.CompletedTask;
    }

    public async Task<User?> GetUserByIdAsync(Guid userId, bool includeRoles = false)
    {
        IQueryable<User> query = _context.Users;
        if (includeRoles)
        {
            query = query
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role);
        }

        return await query.FirstOrDefaultAsync(u => u.Id == userId);
    }

    public async Task<List<Role>> GetAllRolesAsync()
    {
        return await _context.Roles.ToListAsync();
    }

    public async Task<Role?> GetRoleByNameAsync(string roleName)
    {
        return await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName);
    }

    public Task AddRoleAsync(Role role)
    {
        _context.Roles.Add(role);
        return Task.CompletedTask;
    }

    public async Task<bool> UserHasRoleAsync(Guid userId, Guid roleId)
    {
        return await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
    }

    public Task AddUserRoleAsync(UserRole userRole)
    {
        _context.UserRoles.Add(userRole);
        return Task.CompletedTask;
    }

    public Task RemoveUserRolesAsync(IEnumerable<UserRole> userRoles)
    {
        _context.UserRoles.RemoveRange(userRoles);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
