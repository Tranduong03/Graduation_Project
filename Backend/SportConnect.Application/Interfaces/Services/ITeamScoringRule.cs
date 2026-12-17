using SportConnect.Core.Entities;

namespace SportConnect.Application.Interfaces.Services;

public sealed class TeamScoringContext
{
    public required User CurrentUser { get; init; }
    public required Team Team { get; init; }
    public required IReadOnlyList<string> UserSports { get; init; }
    public required IReadOnlyList<string> UserLocations { get; init; }
}

public interface ITeamScoringRule
{
    ScoringContribution Evaluate(TeamScoringContext context);
}
