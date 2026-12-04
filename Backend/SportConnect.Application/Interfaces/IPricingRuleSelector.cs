using SportConnect.Core.Entities;

namespace SportConnect.Application.Interfaces;

public interface IPricingRuleSelector
{
    PriceRule? SelectRule(TimeSpan blockStart, TimeSpan blockEnd, IReadOnlyCollection<PriceRule> rules, int dayOfWeek);
    decimal CalculateBlockPrice(TimeSpan blockStart, TimeSpan blockEnd, IReadOnlyCollection<PriceRule> rules, int dayOfWeek);
    decimal CalculateTotalPrice(DateTime startTime, DateTime endTime, IReadOnlyCollection<PriceRule> rules);
}
