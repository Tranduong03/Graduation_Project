using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Entities;

namespace SportConnect.Application.Interfaces.Services;

public sealed record ScoringContribution(double Score, IReadOnlyList<string> Reasons)
{
    public ScoringContribution(double score, params string[] reasons)
        : this(score, (IReadOnlyList<string>)reasons)
    {
    }
}

public sealed class MatchScoringContext
{
    public required User CurrentUser { get; init; }
    public required MatchDto Match { get; init; }
    public Venue? Venue { get; init; }
    public User? Host { get; init; }
    public required IReadOnlyList<string> UserSports { get; init; }
    public required IReadOnlyList<string> UserLocations { get; init; }
}

public interface IMatchScoringRule
{
    ScoringContribution Evaluate(MatchScoringContext context);
}
