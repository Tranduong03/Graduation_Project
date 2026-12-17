using SportConnect.Application.DTOs.Public;
using SportConnect.Application.DTOs.Recommendation;

namespace SportConnect.Application.Interfaces.Services;

public interface IRecommendationService
{
    Task<IEnumerable<MatchRecommendationDto>> GetMatchRecommendationsAsync(Guid userId);
    Task<IEnumerable<TeamRecommendationDto>> GetTeamRecommendationsAsync(Guid userId);
    Task<MatchDto?> QuickMatchAsync(Guid userId, QuickMatchRequestDto dto);
}
