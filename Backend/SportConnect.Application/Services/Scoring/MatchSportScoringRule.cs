
using SportConnect.Application.Interfaces.Services;
namespace SportConnect.Application.Services.Scoring;

public sealed class MatchSportScoringRule : IMatchScoringRule
{
    public ScoringContribution Evaluate(MatchScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Venue?.SportTypes != null)
        {
            foreach (var userSport in context.UserSports)
            {
                if (string.IsNullOrEmpty(userSport))
                {
                    continue;
                }

                if (context.Venue.SportTypes.Any(st =>
                        !string.IsNullOrEmpty(st) &&
                        (st.Equals(userSport, StringComparison.OrdinalIgnoreCase) ||
                         userSport.Contains(st) ||
                         st.Contains(userSport))))
                {
                    return new ScoringContribution(40, $"Môn thể thao yêu thích: {userSport}");
                }
            }
        }

        if (context.UserSports.Any() && !string.IsNullOrEmpty(context.Match.Title))
        {
            foreach (var userSport in context.UserSports)
            {
                if (!string.IsNullOrEmpty(userSport) &&
                    context.Match.Title.Contains(userSport, StringComparison.OrdinalIgnoreCase))
                {
                    return new ScoringContribution(30, $"Tiêu đề kèo chứa môn thể thao ưu thích: {userSport}");
                }
            }
        }

        return new ScoringContribution(0);
    }
}
