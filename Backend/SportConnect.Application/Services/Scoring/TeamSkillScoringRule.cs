
using SportConnect.Application.Interfaces.Services;
namespace SportConnect.Application.Services.Scoring;

public sealed class TeamSkillScoringRule : ITeamScoringRule
{
    public ScoringContribution Evaluate(TeamScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrEmpty(context.Team.SkillLevel))
        {
            return new ScoringContribution(15, "Nhóm mở rộng cho mọi trình độ");
        }

        var cleanUserLevel = UserPreferenceParser.ExtractSkillLevel(context.CurrentUser.SportsLevel);
        var cleanTeamLevel = UserPreferenceParser.ExtractSkillLevel(context.Team.SkillLevel);

        return cleanUserLevel.Equals(cleanTeamLevel, StringComparison.OrdinalIgnoreCase)
            ? new ScoringContribution(30, $"Cùng trình độ thành viên: {context.Team.SkillLevel}")
            : new ScoringContribution(15, $"Yêu cầu trình độ: {context.Team.SkillLevel}");
    }
}
