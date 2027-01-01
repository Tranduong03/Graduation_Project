using Microsoft.EntityFrameworkCore;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Context;

namespace SportConnect.Infrastructure.Services;

public class AdminModerationService : IAdminModerationService
{
    private static readonly HashSet<string> AllowedBookingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "HOLDING",
        "PENDING",
        "CONFIRMED",
        "CANCELLED",
        "COMPLETED"
    };

    private readonly MyDbContext _db;

    public AdminModerationService(MyDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<(List<AdminBookingItemDto> Items, int TotalCount)> GetBookingsPagedAsync(
        string? search,
        string? status,
        Guid? venueId,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize)
    {
        var query = _db.Bookings
            .AsNoTracking()
            .Include(b => b.Booker)
            .Include(b => b.Court)
                .ThenInclude(c => c.Venue)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var normalized = status.Trim().ToUpperInvariant();
            query = query.Where(b => b.Status == normalized);
        }

        if (venueId.HasValue && venueId.Value != Guid.Empty)
        {
            query = query.Where(b => b.Court.VenueId == venueId.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(b => b.StartTime >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(b => b.StartTime <= to.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(b =>
                b.Court.Venue.Name.ToLower().Contains(s) ||
                b.Court.CourtName.ToLower().Contains(s) ||
                (b.CustomerName != null && b.CustomerName.ToLower().Contains(s)) ||
                (b.CustomerPhone != null && b.CustomerPhone.Contains(s)) ||
                (b.Booker != null && b.Booker.Username.ToLower().Contains(s)) ||
                (b.Booker != null && b.Booker.FullName != null && b.Booker.FullName.ToLower().Contains(s)) ||
                (b.Booker != null && b.Booker.Phone != null && b.Booker.Phone.Contains(s)) ||
                (b.ReceiptUrl != null && b.ReceiptUrl.ToLower().Contains(s)));
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new AdminBookingItemDto
            {
                Id = b.Id,
                OrderNumber = b.OrderNumber,
                VenueId = b.Court.VenueId,
                VenueName = b.Court.Venue.Name,
                CourtId = b.CourtId,
                CourtName = b.Court.CourtName,
                BookerId = b.BookerId,
                BookerName = b.CustomerName ?? (b.Booker != null ? (b.Booker.FullName ?? b.Booker.Username) : "Khách vãng lai"),
                BookerPhone = b.CustomerPhone ?? (b.Booker != null ? b.Booker.Phone : null),
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                TotalPrice = b.TotalPrice,
                Status = b.Status,
                ReceiptUrl = b.ReceiptUrl,
                CancelReason = b.CancelReason,
                CreatedAt = b.CreatedAt
            })
            .ToListAsync();

        return (items, total);
    }

    public async Task<bool> UpdateBookingStatusAsync(Guid bookingId, string status)
    {
        var normalized = (status ?? string.Empty).Trim().ToUpperInvariant();
        if (!AllowedBookingStatuses.Contains(normalized))
        {
            throw new BadRequestException("Trạng thái đơn đặt sân không hợp lệ.", ErrorCodes.BookingInvalidStatus);
        }

        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId)
            ?? throw new NotFoundException("Không tìm thấy đơn đặt sân.", ErrorCodes.BookingNotFound);

        booking.Status = normalized;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(List<AdminMatchItemDto> Items, int TotalCount)> GetMatchesPagedAsync(
        string? search,
        string? status,
        int page,
        int pageSize)
    {
        var query = _db.Matches
            .AsNoTracking()
            .Include(m => m.Host)
            .Include(m => m.Booking)
                .ThenInclude(b => b!.Court)
                    .ThenInclude(c => c.Venue)
            .Include(m => m.MatchPlayers)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var normalized = status.Trim().ToUpperInvariant();
            query = query.Where(m => m.Status == normalized);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(m =>
                m.Title.ToLower().Contains(s) ||
                m.Host.Username.ToLower().Contains(s) ||
                (m.Host.FullName != null && m.Host.FullName.ToLower().Contains(s)) ||
                (m.CustomVenueName != null && m.CustomVenueName.ToLower().Contains(s)) ||
                (m.Booking != null && m.Booking.Court.Venue.Name.ToLower().Contains(s)));
        }

        var total = await query.CountAsync();

        var matches = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = matches.Select(m => new AdminMatchItemDto
        {
            Id = m.Id,
            Title = m.Title,
            HostId = m.HostId,
            HostName = m.Host.FullName ?? m.Host.Username,
            SportType = m.SportType,
            VenueName = m.Booking?.Court?.Venue?.Name ?? m.CustomVenueName ?? "Chưa xác định",
            StartTime = m.Booking?.StartTime ?? m.CustomStartTime,
            EndTime = m.Booking?.EndTime ?? m.CustomEndTime,
            CurrentPlayers = m.MatchPlayers.Count(mp => MatchStatuses.IsActiveParticipant(mp.Status)) + 1,
            MaxPlayers = m.MaxPlayers,
            FeePerPlayer = m.FeePerPlayer,
            Status = m.Status,
            CreatedAt = m.CreatedAt
        }).ToList();

        return (items, total);
    }

    public async Task<bool> CancelMatchAsync(Guid matchId)
    {
        var match = await _db.Matches
            .Include(m => m.MatchPlayers)
            .FirstOrDefaultAsync(m => m.Id == matchId)
            ?? throw new NotFoundException("Không tìm thấy kèo đấu.", ErrorCodes.MatchNotFound);

        match.Status = MatchStatuses.Cancelled;
        foreach (var mp in match.MatchPlayers)
        {
            mp.Status = MatchStatuses.PlayerRejected;
        }

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(List<AdminTeamItemDto> Items, int TotalCount)> GetTeamsPagedAsync(
        string? search,
        string? sportType,
        int page,
        int pageSize)
    {
        var query = _db.Teams
            .AsNoTracking()
            .Include(t => t.Creator)
            .Include(t => t.TeamMembers)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(sportType) && !sportType.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var sport = sportType.Trim().ToLower();
            query = query.Where(t => t.SportType != null && t.SportType.ToLower() == sport);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(t =>
                t.Name.ToLower().Contains(s) ||
                (t.Location != null && t.Location.ToLower().Contains(s)) ||
                t.Creator.Username.ToLower().Contains(s) ||
                (t.Creator.FullName != null && t.Creator.FullName.ToLower().Contains(s)));
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new AdminTeamItemDto
            {
                Id = t.Id,
                Name = t.Name,
                SportType = t.SportType,
                SkillLevel = t.SkillLevel,
                Location = t.Location,
                CreatorId = t.CreatorId,
                CreatorName = t.Creator.FullName ?? t.Creator.Username,
                MemberCount = t.TeamMembers.Count(m => m.Status == "APPROVED"),
                Status = t.Status,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return (items, total);
    }

    public async Task<bool> DeleteTeamAsync(Guid teamId)
    {
        var team = await _db.Teams.FirstOrDefaultAsync(t => t.Id == teamId)
            ?? throw new NotFoundException("Không tìm thấy đội/nhóm.", ErrorCodes.TeamNotFound);

        _db.Teams.Remove(team);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(List<AdminReviewItemDto> Items, int TotalCount)> GetReviewsPagedAsync(
        string? search,
        Guid? venueId,
        int? minRating,
        int? maxRating,
        int page,
        int pageSize)
    {
        var query = _db.Reviews
            .AsNoTracking()
            .Include(r => r.Venue)
            .Include(r => r.User)
            .AsQueryable();

        if (venueId.HasValue && venueId.Value != Guid.Empty)
        {
            query = query.Where(r => r.VenueId == venueId.Value);
        }

        if (minRating.HasValue)
        {
            query = query.Where(r => r.Rating >= minRating.Value);
        }

        if (maxRating.HasValue)
        {
            query = query.Where(r => r.Rating <= maxRating.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(r =>
                r.Venue.Name.ToLower().Contains(s) ||
                r.User.Username.ToLower().Contains(s) ||
                (r.User.FullName != null && r.User.FullName.ToLower().Contains(s)) ||
                (r.Comment != null && r.Comment.ToLower().Contains(s)));
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new AdminReviewItemDto
            {
                Id = r.Id,
                VenueId = r.VenueId,
                VenueName = r.Venue.Name,
                BookingId = r.BookingId,
                UserId = r.UserId,
                UserName = r.User.FullName ?? r.User.Username,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return (items, total);
    }

    public async Task<bool> DeleteReviewAsync(Guid reviewId)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId)
            ?? throw new NotFoundException("Không tìm thấy đánh giá.", ErrorCodes.ReviewNotFound);

        var venueId = review.VenueId;
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();

        var venue = await _db.Venues.FirstOrDefaultAsync(v => v.Id == venueId);
        if (venue != null)
        {
            var remaining = await _db.Reviews
                .AsNoTracking()
                .Where(r => r.VenueId == venueId)
                .Select(r => r.Rating)
                .ToListAsync();

            venue.ReviewCount = remaining.Count;
            venue.AverageRating = remaining.Count == 0
                ? 0
                : Math.Round(remaining.Average(), 1);
            await _db.SaveChangesAsync();
        }

        return true;
    }
}
