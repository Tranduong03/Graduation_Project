using SportConnect.Application.DTOs.Owner;

namespace SportConnect.Application.Interfaces.Services;

public interface IVenuePricingService
{
    Task<IEnumerable<PriceRuleDto>> GetPriceRulesAsync(Guid venueId, Guid ownerId);
    Task<bool> UpsertPriceRulesAsync(Guid venueId, Guid ownerId, List<UpsertPriceRuleDto> dtos);
}
