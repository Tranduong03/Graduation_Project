using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using MatchEntity = SportConnect.Core.Entities.Match;

namespace SportConnect.Application.Services.Bookings;

public class BookingCancellationSyncService : IBookingCancellationSyncService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService? _notificationService;

    public BookingCancellationSyncService(
        IUnitOfWork unitOfWork,
        INotificationService? notificationService = null)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<int> DetachMatchesForCancelledBookingsAsync(IReadOnlyCollection<Guid> bookingIds, string? cancelReason)
    {
        if (bookingIds == null || bookingIds.Count == 0)
        {
            return 0;
        }

        var idSet = bookingIds.Distinct().ToList();
        var affectedMatches = (await _unitOfWork.ReadRepository<MatchEntity>()
            .FindAsync(m =>
                m.BookingId.HasValue &&
                idSet.Contains(m.BookingId.Value) &&
                m.Status != MatchStatuses.Cancelled &&
                m.Status != MatchStatuses.Completed))
            .ToList();

        if (affectedMatches.Count == 0)
        {
            return 0;
        }

        var bookingsById = (await _unitOfWork.ReadRepository<Booking>()
            .FindAsync(b => idSet.Contains(b.Id)))
            .ToDictionary(b => b.Id);

        var courtIds = bookingsById.Values.Select(b => b.CourtId).Distinct().ToList();
        var courtsById = courtIds.Count == 0
            ? new Dictionary<Guid, Court>()
            : (await _unitOfWork.ReadRepository<Court>().FindAsync(c => courtIds.Contains(c.Id)))
                .ToDictionary(c => c.Id);

        var venueIds = courtsById.Values.Select(c => c.VenueId).Distinct().ToList();
        var venuesById = venueIds.Count == 0
            ? new Dictionary<Guid, Venue>()
            : (await _unitOfWork.ReadRepository<Venue>().FindAsync(v => venueIds.Contains(v.Id)))
                .ToDictionary(v => v.Id);

        var matchIds = affectedMatches.Select(m => m.Id).ToList();
        var matchPlayers = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => matchIds.Contains(mp.MatchId)))
            .ToList();

        var playerUserIds = matchPlayers.Select(mp => mp.UserId).Distinct().ToList();
        var usersById = playerUserIds.Count == 0
            ? new Dictionary<Guid, User>()
            : (await _unitOfWork.ReadRepository<User>().FindAsync(u => playerUserIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);

        var reasonText = string.IsNullOrWhiteSpace(cancelReason)
            ? "Đơn đặt sân gắn với kèo đã bị hủy."
            : cancelReason.Trim();

        foreach (var match in affectedMatches)
        {
            if (match.BookingId.HasValue && bookingsById.TryGetValue(match.BookingId.Value, out var booking))
            {
                courtsById.TryGetValue(booking.CourtId, out var court);
                Venue? venue = court != null && venuesById.TryGetValue(court.VenueId, out var v) ? v : null;

                match.CustomVenueName ??= venue?.Name;
                match.CustomCourtName ??= court?.CourtName;
                match.CustomStartTime ??= booking.StartTime;
                match.CustomEndTime ??= booking.EndTime;
            }

            match.BookingId = null;
            match.DetachedFromBookingReason = reasonText;
            _unitOfWork.WriteRepository<MatchEntity>().Update(match);
        }

        await _unitOfWork.CompleteAsync();

        if (_notificationService != null)
        {
            foreach (var match in affectedMatches)
            {
                try
                {
                    await _notificationService.CreateNotificationAsync(
                        match.HostId,
                        "Lịch sân đã bị hủy — kèo chuyển sang sân ngoài ⚠️",
                        $"Đơn đặt sân gắn với kèo '{match.Title}' vừa bị hủy (Lý do: {reasonText}). Kèo đã tự chuyển sang dạng sân ngoài hệ thống để giữ nguyên danh sách người chơi — bạn có thể cập nhật địa điểm/giờ mới hoặc hủy kèo.");
                }
                catch
                {
                    // Non-fatal
                }

                var approvedPlayers = matchPlayers
                    .Where(mp => mp.MatchId == match.Id && MatchStatuses.ShouldNotifyOnMatchCancel(mp.Status))
                    .Select(mp => mp.UserId)
                    .Distinct();

                foreach (var playerId in approvedPlayers)
                {
                    if (usersById.TryGetValue(playerId, out var pUser) && MatchStatuses.IsGuestEmail(pUser.Email))
                    {
                        continue;
                    }

                    try
                    {
                        await _notificationService.CreateNotificationAsync(
                            playerId,
                            "Thông báo thay đổi sân của kèo đấu ⚠️",
                            $"Lịch đặt sân hệ thống của kèo '{match.Title}' vừa bị hủy. Kèo hiện chuyển sang dạng sân ngoài hệ thống — vui lòng theo dõi cập nhật địa điểm/giờ chơi mới từ Host.");
                    }
                    catch
                    {
                        // Non-fatal
                    }
                }
            }
        }

        return affectedMatches.Count;
    }
}
