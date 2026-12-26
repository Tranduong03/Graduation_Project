using Microsoft.EntityFrameworkCore;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;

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
            .AsNoTracking()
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
            .AsNoTracking()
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
            .AsNoTracking()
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

    public async Task<Venue?> GetVenueByIdAsync(Guid venueId)
    {
        return await _context.Venues.FirstOrDefaultAsync(v => v.Id == venueId);
    }

    public async Task<List<Booking>> GetUpcomingActiveBookingsForVenueAsync(Guid venueId, DateTime vnNow)
    {
        return await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Court)
            .Where(b => b.Court.VenueId == venueId &&
                        (b.Status == "PENDING" || b.Status == "CONFIRMED") &&
                        b.EndTime > vnNow)
            .ToListAsync();
    }

    public async Task<AdminVenueDetailDto?> GetVenueDetailByIdAsync(Guid venueId)
    {
        var v = await _context.Venues
            .AsNoTracking()
            .Include(venue => venue.Owner)
            .Include(venue => venue.Courts)
            .Include(venue => venue.PriceRules)
            .Include(venue => venue.Images)
            .FirstOrDefaultAsync(venue => venue.Id == venueId);

        if (v == null)
        {
            return null;
        }

        var avatar = v.Images.FirstOrDefault(i => i.ImageType == "Avatar")?.ImageUrl
                     ?? v.Images.FirstOrDefault()?.ImageUrl;
        var minPrice = v.PriceRules.Count > 0 ? v.PriceRules.Min(pr => pr.Price) : 0m;

        return new AdminVenueDetailDto
        {
            Id = v.Id,
            Name = v.Name,
            Address = v.Address,
            ContactPhone = v.ContactPhone,
            Description = v.Description,
            BankQrUrl = v.BankQrUrl,
            OwnerId = v.OwnerId,
            OwnerName = v.Owner?.FullName ?? v.Owner?.Username ?? string.Empty,
            OwnerEmail = v.Owner?.Email ?? string.Empty,
            Status = v.Status,
            AllowOnlineBooking = v.AllowOnlineBooking,
            SuspendReason = v.SuspendReason,
            SuspendedAt = v.SuspendedAt,
            ReviewedByAdminId = v.ReviewedByAdminId,
            ReviewedAt = v.ReviewedAt,
            OperatingStartHour = v.OperatingStartHour.ToString(@"hh\:mm"),
            OperatingEndHour = v.OperatingEndHour.ToString(@"hh\:mm"),
            SportTypes = v.SportTypes ?? [],
            VenueScale = v.VenueScale,
            CourtCount = v.Courts.Count,
            MinPrice = minPrice,
            AverageRating = v.AverageRating,
            ReviewCount = v.ReviewCount,
            AvatarUrl = avatar,
            CreatedAt = v.CreatedAt,
            GalleryImages = v.Images.Select(i => i.ImageUrl).ToList(),
            Courts = v.Courts
                .OrderBy(c => c.CourtName)
                .Select(c => new AdminVenueCourtItemDto
                {
                    Id = c.Id,
                    CourtName = c.CourtName,
                    SportType = c.SportType,
                    Status = c.Status
                })
                .ToList(),
            PriceRules = v.PriceRules
                .OrderBy(pr => pr.DayOfWeek)
                .ThenBy(pr => pr.StartHour)
                .Select(pr => new AdminVenuePriceRuleItemDto
                {
                    DayOfWeek = pr.DayOfWeek,
                    StartHour = pr.StartHour.ToString(@"hh\:mm"),
                    EndHour = pr.EndHour.ToString(@"hh\:mm"),
                    Price = pr.Price,
                    SportType = pr.SportType
                })
                .ToList()
        };
    }

    public async Task<(List<AdminVenueListItemDto> Items, int TotalCount)> GetVenuesPagedAsync(
        string? search, string? status, int page, int pageSize)
    {
        var query = _context.Venues
            .AsNoTracking()
            .Include(v => v.Owner)
            .Include(v => v.Courts)
            .Include(v => v.PriceRules)
            .Include(v => v.Images)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(v => v.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(v =>
                v.Name.ToLower().Contains(s) ||
                v.Address.ToLower().Contains(s) ||
                (v.ContactPhone != null && v.ContactPhone.Contains(s)) ||
                (v.Owner != null && (v.Owner.Username.ToLower().Contains(s) ||
                                     v.Owner.Email.ToLower().Contains(s) ||
                                     (v.Owner.FullName != null && v.Owner.FullName.ToLower().Contains(s)))));
        }

        var total = await query.CountAsync();

        var venues = await query
            .OrderByDescending(v => v.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = venues.Select(v =>
        {
            var avatar = v.Images.FirstOrDefault(i => i.ImageType == "Avatar")?.ImageUrl
                         ?? v.Images.FirstOrDefault()?.ImageUrl;
            var minPrice = v.PriceRules.Count > 0 ? v.PriceRules.Min(pr => pr.Price) : 0m;

            return new AdminVenueListItemDto
            {
                Id = v.Id,
                Name = v.Name,
                Address = v.Address,
                ContactPhone = v.ContactPhone,
                Description = v.Description,
                OwnerId = v.OwnerId,
                OwnerName = v.Owner?.FullName ?? v.Owner?.Username ?? string.Empty,
                OwnerEmail = v.Owner?.Email ?? string.Empty,
                Status = v.Status,
                AllowOnlineBooking = v.AllowOnlineBooking,
                SuspendReason = v.SuspendReason,
                SuspendedAt = v.SuspendedAt,
                ReviewedByAdminId = v.ReviewedByAdminId,
                ReviewedAt = v.ReviewedAt,
                OperatingStartHour = v.OperatingStartHour.ToString(@"hh\:mm"),
                OperatingEndHour = v.OperatingEndHour.ToString(@"hh\:mm"),
                SportTypes = v.SportTypes ?? [],
                VenueScale = v.VenueScale,
                CourtCount = v.Courts.Count,
                MinPrice = minPrice,
                AverageRating = v.AverageRating,
                ReviewCount = v.ReviewCount,
                AvatarUrl = avatar,
                CreatedAt = v.CreatedAt
            };
        }).ToList();

        return (items, total);
    }

    public async Task<AdminDashboardStatsDto> GetDashboardStatsAsync(DateTime vnNow)
    {
        var todayStartVn = vnNow.Date;
        var tomorrowStartVn = todayStartVn.AddDays(1);
        var sevenDaysAgoVn = todayStartVn.AddDays(-6);
        var utc30DaysAgo = DateTime.UtcNow.AddDays(-30);
        var utc7DaysAgo = DateTime.UtcNow.AddDays(-7);

        var totalUsers = await _context.Users.AsNoTracking().CountAsync();
        var activeUsers = await _context.Users.AsNoTracking().CountAsync(u => u.Status);
        var newUsersLast30Days = await _context.Users.AsNoTracking().CountAsync(u => u.CreatedAt >= utc30DaysAgo);

        var totalVenues = await _context.Venues.AsNoTracking().CountAsync();
        var activeVenues = await _context.Venues.AsNoTracking().CountAsync(v => v.Status == "ACTIVE");
        var inactiveVenues = await _context.Venues.AsNoTracking().CountAsync(v => v.Status == "INACTIVE");
        var pendingVenues = await _context.Venues.AsNoTracking().CountAsync(v => v.Status == "PENDING_APPROVAL");

        var pendingOwnerRequests = await _context.OwnerProfiles
            .AsNoTracking()
            .CountAsync(op => op.OnboardingStatus == "Completed" && op.VerificationStatus == "Pending");

        var totalBookings = await _context.Bookings.AsNoTracking().CountAsync();
        var confirmedBookings = await _context.Bookings
            .AsNoTracking()
            .CountAsync(b => b.Status == "CONFIRMED" || b.Status == "COMPLETED");
        var todayBookings = await _context.Bookings
            .AsNoTracking()
            .CountAsync(b => b.StartTime >= todayStartVn && b.StartTime < tomorrowStartVn && b.Status != "CANCELLED");

        var totalRevenue = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.Status == "CONFIRMED" || b.Status == "COMPLETED")
            .SumAsync(b => (decimal?)b.TotalPrice) ?? 0m;

        var totalMatches = await _context.Matches.AsNoTracking().CountAsync();
        var openMatches = await _context.Matches.AsNoTracking().CountAsync(m => m.Status == "OPEN");
        var activeTeams = await _context.Teams.AsNoTracking().CountAsync(t => t.Status == "ACTIVE");

        var recentBookingsRaw = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.StartTime >= sevenDaysAgoVn && b.StartTime < tomorrowStartVn && b.Status != "CANCELLED")
            .Select(b => new { b.StartTime, b.TotalPrice, b.Status })
            .ToListAsync();

        var recentUsersDates = await _context.Users
            .AsNoTracking()
            .Where(u => u.CreatedAt >= utc7DaysAgo)
            .Select(u => u.CreatedAt)
            .ToListAsync();

        var last7Days = new List<AdminDailyStatDto>(7);
        for (var i = 0; i < 7; i++)
        {
            var day = sevenDaysAgoVn.AddDays(i);
            var nextDay = day.AddDays(1);
            var dayBookings = recentBookingsRaw.Where(b => b.StartTime >= day && b.StartTime < nextDay).ToList();
            var dayRevenue = dayBookings
                .Where(b => b.Status == "CONFIRMED" || b.Status == "COMPLETED")
                .Sum(b => b.TotalPrice);
            var dayNewUsers = recentUsersDates.Count(createdAt =>
                createdAt.AddHours(7).Date == day.Date);

            last7Days.Add(new AdminDailyStatDto
            {
                Date = day.ToString("yyyy-MM-dd"),
                BookingsCount = dayBookings.Count,
                Revenue = dayRevenue,
                NewUsersCount = dayNewUsers
            });
        }

        var recentUsersEntities = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .OrderByDescending(u => u.CreatedAt)
            .Take(8)
            .ToListAsync();

        var recentUsers = recentUsersEntities.Select(u => new UserListItemDto
        {
            Id = u.Id,
            Username = u.Username,
            FullName = u.FullName,
            Email = u.Email,
            Phone = u.Phone,
            AvatarUrl = u.AvatarUrl,
            Status = u.Status,
            TrustScore = u.TrustScore,
            CreatedAt = u.CreatedAt,
            Roles = u.UserRoles
                .Where(ur => ur.Role != null)
                .Select(ur => ur.Role.RoleName)
                .ToList()
        }).ToList();

        return new AdminDashboardStatsDto
        {
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            LockedUsers = Math.Max(0, totalUsers - activeUsers),
            NewUsersLast30Days = newUsersLast30Days,
            TotalVenues = totalVenues,
            ActiveVenues = activeVenues,
            InactiveVenues = inactiveVenues,
            PendingVenues = pendingVenues,
            PendingOwnerRequests = pendingOwnerRequests,
            TotalBookings = totalBookings,
            ConfirmedBookings = confirmedBookings,
            TodayBookings = todayBookings,
            TotalRevenue = totalRevenue,
            TotalMatches = totalMatches,
            OpenMatches = openMatches,
            ActiveTeams = activeTeams,
            Last7Days = last7Days,
            RecentUsers = recentUsers
        };
    }

    public async Task<bool> HasVenueImagesAsync(Guid venueId)
    {
        return await _context.VenueImages.AsNoTracking().AnyAsync(vi => vi.VenueId == venueId);
    }

    public async Task<List<string>> GetVenueImageUrlsAsync(Guid venueId)
    {
        return await _context.VenueImages
            .AsNoTracking()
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
        return await _context.Roles.AsNoTracking().ToListAsync();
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
        return await _context.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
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
