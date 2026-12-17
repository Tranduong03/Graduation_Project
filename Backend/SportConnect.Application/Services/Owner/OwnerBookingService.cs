using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;

namespace SportConnect.Application.Services.Owner;

public class OwnerBookingService : IOwnerBookingService
{
    private static readonly HashSet<string> AllowedBookingStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "HOLDING",
        "PENDING",
        "CONFIRMED",
        "CANCELLED",
        "COMPLETED"
    };

    private readonly IUnitOfWork _unitOfWork;

    public OwnerBookingService(IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<BookingDto>> GetOwnerBookingsAsync(Guid ownerId)
    {
        var (venues, courts) = await LoadOwnerVenuesAndCourtsAsync(ownerId);
        if (venues.Count == 0 || courts.Count == 0)
        {
            return new List<BookingDto>();
        }

        var courtIds = courts.Select(c => c.Id).Distinct().ToList();
        var bookings = (await _unitOfWork.ReadRepository<Booking>().FindAsync(b => courtIds.Contains(b.CourtId)))
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

        if (bookings.Count == 0)
        {
            return new List<BookingDto>();
        }

        return await BookingDtoMapper.MapToDtosAsync(
            _unitOfWork,
            bookings,
            includeBookerDetails: true,
            preloadedCourts: courts.ToDictionary(c => c.Id),
            preloadedVenues: venues.ToDictionary(v => v.Id));
    }

    public async Task<bool> UpdateBookingStatusAsync(Guid bookingId, Guid ownerId, string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return false;
        }

        var normalizedStatus = status.Trim().ToUpperInvariant();
        if (!AllowedBookingStatuses.Contains(normalizedStatus))
        {
            return false;
        }

        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId);
        if (booking == null)
        {
            return false;
        }

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(booking.CourtId);
        if (court == null)
        {
            return false;
        }

        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId);
        if (venue == null || venue.OwnerId != ownerId)
        {
            return false;
        }

        booking.Status = normalizedStatus;
        _unitOfWork.WriteRepository<Booking>().Update(booking);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<OwnerDashboardStatsDto> GetOwnerDashboardStatsAsync(Guid ownerId)
    {
        var (venues, courts) = await LoadOwnerVenuesAndCourtsAsync(ownerId);
        if (venues.Count == 0)
        {
            return new OwnerDashboardStatsDto();
        }

        var venueIds = venues.Select(v => v.Id).Distinct().ToList();
        var courtIds = courts.Select(c => c.Id).Distinct().ToList();

        var now = VietnamTime.Now;
        var startOfDay = now.Date;
        var endOfDay = startOfDay.AddDays(1).AddTicks(-1);
        var startOfWeek = GetStartOfWeekMonday(now);
        var endOfWeek = startOfWeek.AddDays(7).AddTicks(-1);

        var minBookingQueryTime = startOfWeek < startOfDay ? startOfWeek : startOfDay;
        var allBookings = courtIds.Count == 0
            ? new List<Booking>()
            : (await _unitOfWork.ReadRepository<Booking>().FindAsync(b =>
                courtIds.Contains(b.CourtId) &&
                b.Status != "CANCELLED" &&
                b.StartTime >= minBookingQueryTime &&
                b.StartTime <= endOfWeek))
                .ToList();

        var todayBookingsCount = allBookings.Count(b => b.StartTime >= startOfDay && b.StartTime <= endOfDay);
        var weeklyRevenue = allBookings
            .Where(b => b.StartTime >= startOfWeek && b.StartTime <= endOfWeek && b.Status == "CONFIRMED")
            .Sum(b => b.TotalPrice);

        var allReviews = (await _unitOfWork.ReadRepository<Review>().FindAsync(r =>
            venueIds.Contains(r.VenueId) &&
            r.CreatedAt >= startOfWeek &&
            r.CreatedAt <= endOfWeek))
            .ToList();

        return new OwnerDashboardStatsDto
        {
            TodayBookings = todayBookingsCount,
            WeeklyRevenue = weeklyRevenue,
            NewReviews = allReviews.Count
        };
    }

    private async Task<(List<Venue> Venues, List<Court> Courts)> LoadOwnerVenuesAndCourtsAsync(Guid ownerId)
    {
        var venues = (await _unitOfWork.ReadRepository<Venue>().FindAsync(v => v.OwnerId == ownerId)).ToList();
        if (venues.Count == 0)
        {
            return (venues, new List<Court>());
        }

        var venueIds = venues.Select(v => v.Id).Distinct().ToList();
        var courts = (await _unitOfWork.ReadRepository<Court>().FindAsync(c => venueIds.Contains(c.VenueId))).ToList();
        return (venues, courts);
    }

    /// <summary>
    /// Tính thứ Hai đầu tuần (00:00:00) cho bất kỳ ngày nào trong tuần, kể cả Chủ Nhật (DayOfWeek == 0).
    /// </summary>
    public static DateTime GetStartOfWeekMonday(DateTime dateTime)
    {
        var diffFromMonday = ((int)dateTime.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return dateTime.Date.AddDays(-diffFromMonday);
    }
}
