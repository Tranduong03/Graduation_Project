
using SportConnect.Application.Interfaces.Services;
namespace SportConnect.Application.Services.Scoring;

public sealed class TeamSportScoringRule : ITeamScoringRule
{
    public ScoringContribution Evaluate(TeamScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrEmpty(context.Team.SportType))
        {
            return new ScoringContribution(0);
        }

        foreach (var userSport in context.UserSports)
        {
            if (string.IsNullOrEmpty(userSport))
            {
                continue;
            }

            if (context.Team.SportType.Equals(userSport, StringComparison.OrdinalIgnoreCase) ||
                context.Team.SportType.Contains(userSport, StringComparison.OrdinalIgnoreCase) ||
                userSport.Contains(context.Team.SportType, StringComparison.OrdinalIgnoreCase))
            {
                return new ScoringContribution(45, $"Nhóm chơi môn yêu thích của bạn: {context.Team.SportType}");
            }
        }

        return !context.UserSports.Any()
            ? new ScoringContribution(20)
            : new ScoringContribution(0);
    }
}
