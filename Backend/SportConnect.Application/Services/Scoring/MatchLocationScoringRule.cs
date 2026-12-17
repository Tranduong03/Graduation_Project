
using SportConnect.Application.Interfaces.Services;
namespace SportConnect.Application.Services.Scoring;

public sealed class MatchLocationScoringRule : IMatchScoringRule
{
    public ScoringContribution Evaluate(MatchScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Venue == null)
        {
            return new ScoringContribution(0);
        }

        if (!string.IsNullOrEmpty(context.Venue.Address))
        {
            foreach (var loc in context.UserLocations)
            {
                if (!string.IsNullOrEmpty(loc) &&
                    context.Venue.Address.Contains(loc, StringComparison.OrdinalIgnoreCase))
                {
                    return new ScoringContribution(20, $"Địa điểm thuận tiện: {loc}");
                }
            }
        }

        var district = UserPreferenceParser.ExtractDistrict(context.Venue.Address);
        return string.IsNullOrEmpty(district)
            ? new ScoringContribution(0)
            : new ScoringContribution(10, $"Địa điểm: {district}");
    }
}
