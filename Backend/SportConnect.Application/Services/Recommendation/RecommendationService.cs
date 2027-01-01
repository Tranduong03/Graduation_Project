using SportConnect.Application.DTOs.Public;
using SportConnect.Application.DTOs.Recommendation;
using SportConnect.Application.Services.Scoring;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Teams;

namespace SportConnect.Application.Services.Recommendation;

public class RecommendationService : IRecommendationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMatchService _matchService;
    private readonly IReadOnlyList<IMatchScoringRule> _matchRules;
    private readonly IReadOnlyList<ITeamScoringRule> _teamRules;

    public RecommendationService(
        IUnitOfWork unitOfWork,
        IMatchService matchService,
        IEnumerable<IMatchScoringRule> matchRules,
        IEnumerable<ITeamScoringRule> teamRules)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(matchService);
        ArgumentNullException.ThrowIfNull(matchRules);
        ArgumentNullException.ThrowIfNull(teamRules);

        _unitOfWork = unitOfWork;
        _matchService = matchService;
        _matchRules = matchRules.ToList();
        _teamRules = teamRules.ToList();
    }

    public async Task<IEnumerable<MatchRecommendationDto>> GetMatchRecommendationsAsync(Guid userId)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId)
            ?? throw new NotFoundException("User not found.", ErrorCodes.AuthUserNotFound);

        var viewerMatches = (await _matchService.GetAllMatchesAsync("OPEN", userId, false))?.ToList();
        var allMatches = viewerMatches is { Count: > 0 }
            ? viewerMatches
            : (await _matchService.GetAllMatchesAsync("OPEN"))?.ToList() ?? [];
        var candidateMatches = allMatches
            .Where(m => m.HostId != userId && (m.Players == null || !m.Players.Any(p => p.UserId == userId)))
            .ToList();

        if (candidateMatches.Count == 0)
        {
            return Enumerable.Empty<MatchRecommendationDto>();
        }

        var batchData = await LoadMatchBatchDataAsync(userId, user, candidateMatches);
        var userLocations = UserPreferenceParser.ResolveLocations(user);
        var recommendations = new List<MatchRecommendationDto>(candidateMatches.Count);

        foreach (var match in candidateMatches)
        {
            Booking? booking = null;
            if (match.BookingId.HasValue)
            {
                batchData.BookingsById.TryGetValue(match.BookingId.Value, out booking);
            }

            Court? court = null;
            if (booking != null)
            {
                batchData.CourtsById.TryGetValue(booking.CourtId, out court);
            }

            Venue? venue = null;
            if (court != null)
            {
                batchData.VenuesById.TryGetValue(court.VenueId, out venue);
            }

            batchData.HostsById.TryGetValue(match.HostId, out var host);

            var context = new MatchScoringContext
            {
                CurrentUser = user,
                Match = match,
                Venue = venue,
                Host = host,
                UserSports = batchData.UserSports,
                UserLocations = userLocations
            };

            var (score, reasons) = AggregateScore(_matchRules.Select(rule => rule.Evaluate(context)));
            recommendations.Add(new MatchRecommendationDto
            {
                Match = match,
                MatchScore = score,
                MatchReasons = reasons
            });
        }

        return recommendations.OrderByDescending(r => r.MatchScore).Take(10);
    }

    public async Task<IEnumerable<TeamRecommendationDto>> GetTeamRecommendationsAsync(Guid userId)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId)
            ?? throw new NotFoundException("User not found.", ErrorCodes.AuthUserNotFound);

        var allTeams = (await _unitOfWork.ReadRepository<Team>().FindAsync(t => t.Status == "ACTIVE")).ToList();
        var userMemberships = (await _unitOfWork.ReadRepository<TeamMember>().FindAsync(tm => tm.UserId == userId)).ToList();
        var joinedTeamIds = userMemberships.Select(m => m.TeamId).ToHashSet();

        var candidateTeams = allTeams
            .Where(t => !joinedTeamIds.Contains(t.Id) && t.CreatorId != userId)
            .ToList();

        if (candidateTeams.Count == 0)
        {
            return Enumerable.Empty<TeamRecommendationDto>();
        }

        var userSports = UserPreferenceParser.ResolveBaseSports(user);
        var userLocations = UserPreferenceParser.ResolveLocations(user);
        var scoredTeams = new List<(Team Team, double Score, List<string> Reasons)>(candidateTeams.Count);

        foreach (var team in candidateTeams)
        {
            var context = new TeamScoringContext
            {
                CurrentUser = user,
                Team = team,
                UserSports = userSports,
                UserLocations = userLocations
            };

            var (score, reasons) = AggregateScore(_teamRules.Select(rule => rule.Evaluate(context)));
            scoredTeams.Add((team, score, reasons));
        }

        // Chấm điểm & cắt Top 10 trước khi batch-load TeamMember/User qua TeamMapper
        var topTeams = scoredTeams
            .OrderByDescending(x => x.Score)
            .Take(10)
            .ToList();

        var teamDtosById = (await TeamMapper.MapToDtosAsync(_unitOfWork, topTeams.Select(x => x.Team).ToList()))
            .ToDictionary(dto => dto.Id);

        return topTeams.Select(x => new TeamRecommendationDto
        {
            Team = teamDtosById[x.Team.Id],
            MatchScore = x.Score,
            MatchReasons = x.Reasons
        }).ToList();
    }

    public async Task<MatchDto?> QuickMatchAsync(Guid userId, QuickMatchRequestDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var viewerMatches = (await _matchService.GetAllMatchesAsync("OPEN", userId, false))?.ToList();
        var allMatches = viewerMatches is { Count: > 0 }
            ? viewerMatches
            : (await _matchService.GetAllMatchesAsync("OPEN"))?.ToList() ?? [];
        var query = allMatches.Where(m =>
            (m.Players == null || !m.Players.Any(p => p.UserId == userId)) &&
            m.HostId != userId);

        if (!string.IsNullOrEmpty(dto.SportType))
        {
            query = query.Where(m =>
                (!string.IsNullOrEmpty(m.Title) && m.Title.Contains(dto.SportType, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(m.VenueName) && m.VenueName.Contains(dto.SportType, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrEmpty(dto.SkillLevel))
        {
            var cleanReqLevel = UserPreferenceParser.ExtractSkillLevel(dto.SkillLevel);
            query = query.Where(m =>
            {
                var cleanMatchLevel = UserPreferenceParser.ExtractSkillLevel(m.SkillLevel);
                return cleanMatchLevel.Equals(cleanReqLevel, StringComparison.OrdinalIgnoreCase) ||
                       cleanMatchLevel.Equals("OPEN", StringComparison.OrdinalIgnoreCase) ||
                       cleanMatchLevel.Equals("ALL", StringComparison.OrdinalIgnoreCase);
            });
        }

        if (!string.IsNullOrEmpty(dto.PreferredLocation))
        {
            query = query.Where(m =>
                !string.IsNullOrEmpty(m.VenueName) &&
                m.VenueName.Contains(dto.PreferredLocation, StringComparison.OrdinalIgnoreCase));
        }

        return query.OrderByDescending(m => m.MaxPlayers - m.CurrentPlayers).FirstOrDefault();
    }

    private async Task<MatchBatchData> LoadMatchBatchDataAsync(
        Guid userId,
        User user,
        IReadOnlyCollection<MatchDto> candidateMatches)
    {
        var bookingIds = candidateMatches
            .Where(m => m.BookingId.HasValue)
            .Select(m => m.BookingId!.Value)
            .Distinct()
            .ToList();

        var bookingsById = bookingIds.Count == 0
            ? new Dictionary<Guid, Booking>()
            : (await _unitOfWork.ReadRepository<Booking>().FindAsync(b => bookingIds.Contains(b.Id)))
                .ToDictionary(b => b.Id);

        var courtIds = bookingsById.Values
            .Select(b => b.CourtId)
            .Distinct()
            .ToList();

        var courtsById = courtIds.Count == 0
            ? new Dictionary<Guid, Court>()
            : (await _unitOfWork.ReadRepository<Court>().FindAsync(c => courtIds.Contains(c.Id)))
                .ToDictionary(c => c.Id);

        var userSports = UserPreferenceParser.ResolveBaseSports(user);
        var favoriteVenueIds = new List<Guid>();
        if (!userSports.Any())
        {
            favoriteVenueIds = (await _unitOfWork.ReadRepository<FavoriteVenue>()
                .FindAsync(fv => fv.UserId == userId))
                .Select(fv => fv.VenueId)
                .Distinct()
                .ToList();
        }

        var venueIds = courtsById.Values
            .Select(c => c.VenueId)
            .Concat(favoriteVenueIds)
            .Distinct()
            .ToList();

        var venuesById = venueIds.Count == 0
            ? new Dictionary<Guid, Venue>()
            : (await _unitOfWork.ReadRepository<Venue>().FindAsync(v => venueIds.Contains(v.Id)))
                .ToDictionary(v => v.Id);

        if (!userSports.Any() && favoriteVenueIds.Count > 0)
        {
            foreach (var favVenueId in favoriteVenueIds)
            {
                if (venuesById.TryGetValue(favVenueId, out var favVenue) && favVenue.SportTypes != null)
                {
                    userSports.AddRange(favVenue.SportTypes);
                }
            }

            userSports = userSports.Distinct().ToList();
        }

        var hostIds = candidateMatches
            .Select(m => m.HostId)
            .Distinct()
            .ToList();

        var hostsById = hostIds.Count == 0
            ? new Dictionary<Guid, User>()
            : (await _unitOfWork.ReadRepository<User>().FindAsync(u => hostIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);

        return new MatchBatchData(bookingsById, courtsById, venuesById, hostsById, userSports);
    }

    private static (double Score, List<string> Reasons) AggregateScore(IEnumerable<ScoringContribution> contributions)
    {
        double totalScore = 0;
        var reasons = new List<string>();

        foreach (var contribution in contributions)
        {
            if (contribution == null)
            {
                continue;
            }

            totalScore += contribution.Score;
            if (contribution.Reasons is { Count: > 0 })
            {
                reasons.AddRange(contribution.Reasons.Where(r => !string.IsNullOrEmpty(r)));
            }
        }

        return (Math.Min(100, Math.Round(totalScore)), reasons.Distinct().ToList());
    }

    private sealed record MatchBatchData(
        Dictionary<Guid, Booking> BookingsById,
        Dictionary<Guid, Court> CourtsById,
        Dictionary<Guid, Venue> VenuesById,
        Dictionary<Guid, User> HostsById,
        List<string> UserSports);
}
