
using SportConnect.Application.Interfaces.Services;
namespace SportConnect.Application.Services.Scoring;

public sealed class MatchSkillScoringRule : IMatchScoringRule
{
    public ScoringContribution Evaluate(MatchScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrEmpty(context.Match.SkillLevel))
        {
            return new ScoringContribution(15, "Kèo đấu tự do");
        }

        var cleanUserLevel = UserPreferenceParser.ExtractSkillLevel(context.CurrentUser.SportsLevel);
        var cleanMatchLevel = UserPreferenceParser.ExtractSkillLevel(context.Match.SkillLevel);

        if (cleanUserLevel.Equals(cleanMatchLevel, StringComparison.OrdinalIgnoreCase))
        {
            return new ScoringContribution(30, $"Phù hợp trình độ: {context.Match.SkillLevel}");
        }

        if (cleanMatchLevel.Equals("OPEN", StringComparison.OrdinalIgnoreCase) ||
            cleanMatchLevel.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            return new ScoringContribution(20, "Kèo giao lưu mọi trình độ");
        }

        return new ScoringContribution(10, $"Trình độ đề xuất: {context.Match.SkillLevel}");
    }
}
