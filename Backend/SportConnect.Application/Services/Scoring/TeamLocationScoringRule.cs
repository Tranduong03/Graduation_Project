
using SportConnect.Application.Interfaces.Services;
namespace SportConnect.Application.Services.Scoring;

public sealed class TeamLocationScoringRule : ITeamScoringRule
{
    public ScoringContribution Evaluate(TeamScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrEmpty(context.Team.Location))
        {
            return new ScoringContribution(10);
        }

        foreach (var loc in context.UserLocations)
        {
            if (string.IsNullOrEmpty(loc))
            {
                continue;
            }

            if (context.Team.Location.Contains(loc, StringComparison.OrdinalIgnoreCase) ||
                loc.Contains(context.Team.Location, StringComparison.OrdinalIgnoreCase))
            {
                return new ScoringContribution(25, $"Khu vực hoạt động thuận tiện: {context.Team.Location}");
            }
        }

        return new ScoringContribution(10, $"Khu vực: {context.Team.Location}");
    }
}
