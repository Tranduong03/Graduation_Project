using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using MatchEntity = SportConnect.Core.Entities.Match;
using SportConnect.Application.Interfaces.Repositories;

namespace SportConnect.Application.Services.Matches;

/// <summary>
/// Ánh xạ danh sách hoặc một Match sang MatchDto, tái sử dụng chung giữa GetAllMatchesAsync và GetMatchByIdAsync.
/// </summary>
public static class MatchDtoMapper
{
    public static async Task<MatchDto?> MapToDtoAsync(
        IUnitOfWork unitOfWork,
        MatchEntity? match,
        Guid? viewerUserId = null,
        bool isAdmin = false)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);

        if (match == null)
        {
            return null;
        }

        var dtos = await MapToDtosAsync(unitOfWork, new[] { match }, viewerUserId, isAdmin);
        return dtos.FirstOrDefault();
    }

    public static async Task<List<MatchDto>> MapToDtosAsync(
        IUnitOfWork unitOfWork,
        IReadOnlyCollection<MatchEntity> matches,
        Guid? viewerUserId = null,
        bool isAdmin = false)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(matches);

        if (matches.Count == 0)
        {
            return new List<MatchDto>();
        }

        var matchIds = matches.Select(m => m.Id).Distinct().ToList();
        var matchPlayers = (await unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => matchIds.Contains(mp.MatchId)))
            .ToList();

        var userIds = matches.Select(m => m.HostId)
            .Concat(matchPlayers.Select(mp => mp.UserId))
            .Distinct()
            .ToList();

        var users = userIds.Count == 0
            ? new Dictionary<Guid, User>()
            : (await unitOfWork.ReadRepository<User>().FindAsync(u => userIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);

        var bookingIds = matches
            .Where(m => m.BookingId.HasValue)
            .Select(m => m.BookingId!.Value)
            .Distinct()
            .ToList();

        var bookings = bookingIds.Count == 0
            ? new Dictionary<Guid, Booking>()
            : (await unitOfWork.ReadRepository<Booking>().FindAsync(b => bookingIds.Contains(b.Id)))
                .ToDictionary(b => b.Id);

        var courtIds = bookings.Values
            .Select(b => b.CourtId)
            .Distinct()
            .ToList();

        var courts = courtIds.Count == 0
            ? new Dictionary<Guid, Court>()
            : (await unitOfWork.ReadRepository<Court>().FindAsync(c => courtIds.Contains(c.Id)))
                .ToDictionary(c => c.Id);

        var venueIds = courts.Values
            .Select(c => c.VenueId)
            .Distinct()
            .ToList();

        var venues = venueIds.Count == 0
            ? new Dictionary<Guid, Venue>()
            : (await unitOfWork.ReadRepository<Venue>().FindAsync(v => venueIds.Contains(v.Id)))
                .ToDictionary(v => v.Id);

        var playersByMatchId = matchPlayers
            .GroupBy(mp => mp.MatchId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return matches.Select(match =>
        {
            Booking? booking = null;
            if (match.BookingId.HasValue)
            {
                bookings.TryGetValue(match.BookingId.Value, out booking);
            }

            var court = booking != null && courts.TryGetValue(booking.CourtId, out var foundCourt) ? foundCourt : null;
            var venue = court != null && venues.TryGetValue(court.VenueId, out var foundVenue) ? foundVenue : null;
            users.TryGetValue(match.HostId, out var host);

            var playersForMatch = playersByMatchId.TryGetValue(match.Id, out var mpList)
                ? mpList
                : new List<MatchPlayer>();

            var fullPlayerDtos = playersForMatch.Select(mp =>
            {
                users.TryGetValue(mp.UserId, out var pUser);
                var isGuest = MatchStatuses.IsGuestEmail(pUser?.Email);
                return new MatchPlayerDto
                {
                    UserId = mp.UserId,
                    UserName = pUser?.FullName ?? pUser?.Username ?? "Unknown",
                    Status = mp.Status,
                    JoinedAt = mp.JoinedAt,
                    IsGuest = isGuest,
                    AutoApprovalNotes = mp.AutoApprovalNotes,
                    TrustScore = isGuest ? null : pUser?.TrustScore,
                    NoShowCount = isGuest ? null : pUser?.NoShowCount,
                    CompletedMatchesCount = isGuest ? null : pUser?.CompletedMatchesCount,
                    SportsLevel = isGuest ? null : pUser?.SportsLevel,
                    ExperienceMonths = isGuest ? null : pUser?.ExperienceMonths
                };
            }).ToList();

            var realCurrentPlayers = fullPlayerDtos.Count(p => MatchStatuses.IsActiveParticipant(p.Status)) + 1;
            var isFull = realCurrentPlayers >= match.MaxPlayers || string.Equals(match.Status, MatchStatuses.Full, StringComparison.OrdinalIgnoreCase);
            var canViewCount = match.ShowPlayerCount || isAdmin || (viewerUserId.HasValue && viewerUserId.Value == match.HostId);

            var visiblePlayers = canViewCount
                ? fullPlayerDtos
                : (viewerUserId.HasValue
                    ? fullPlayerDtos.Where(p => p.UserId == viewerUserId.Value).ToList()
                    : new List<MatchPlayerDto>());

            return new MatchDto
            {
                Id = match.Id,
                BookingId = match.BookingId,
                BookingStatus = booking?.Status,
                IsVerifiedVenueBooking = booking != null && string.Equals(booking.Status, "CONFIRMED", StringComparison.OrdinalIgnoreCase),
                HostId = match.HostId,
                HostName = host?.FullName ?? host?.Username ?? "Unknown",
                Title = match.Title,
                SkillLevel = match.SkillLevel,
                MaxPlayers = canViewCount ? match.MaxPlayers : 0,
                CurrentPlayers = canViewCount ? realCurrentPlayers : 0,
                ShowPlayerCount = match.ShowPlayerCount,
                IsPlayerCountHidden = !canViewCount,
                IsFull = isFull,
                ApprovalMode = match.ApprovalMode,
                ApprovalCriteria = MatchAutoApprovalEvaluator.DeserializeCriteria(match.ApprovalCriteriaJson),
                DetachedFromBookingReason = match.DetachedFromBookingReason,
                FeePerPlayer = match.FeePerPlayer,
                Status = match.Status,
                CreatedAt = match.CreatedAt,
                VenueName = venue?.Name ?? match.CustomVenueName ?? "N/A",
                CourtName = !string.IsNullOrEmpty(match.CustomCourtName) ? match.CustomCourtName : (court?.CourtName ?? "N/A"),
                VenueAddress = venue?.Address ?? (string.IsNullOrEmpty(match.District) ? (match.Province ?? string.Empty) : $"{match.District}, {match.Province}"),
                StartTime = booking?.StartTime ?? match.CustomStartTime ?? DateTime.MinValue,
                EndTime = booking?.EndTime ?? match.CustomEndTime ?? DateTime.MinValue,
                Province = match.Province,
                District = match.District,
                GoogleMapUrl = match.GoogleMapUrl,
                CourtCount = match.CourtCount,
                GenderPreference = match.GenderPreference,
                MaleFee = match.MaleFee,
                FemaleFee = match.FemaleFee,
                FeeVariance = match.FeeVariance,
                MaleSkillLevels = match.MaleSkillLevels,
                FemaleSkillLevels = match.FemaleSkillLevels,
                MaleSkillNotes = match.MaleSkillNotes,
                FemaleSkillNotes = match.FemaleSkillNotes,
                Players = visiblePlayers
            };
        }).ToList();
    }
}
