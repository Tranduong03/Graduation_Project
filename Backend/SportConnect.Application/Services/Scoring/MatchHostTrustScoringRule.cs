
using SportConnect.Application.Interfaces.Services;
namespace SportConnect.Application.Services.Scoring;

public sealed class MatchHostTrustScoringRule : IMatchScoringRule
{
    public ScoringContribution Evaluate(MatchScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Host == null)
        {
            return new ScoringContribution(0);
        }

        var hostScore = context.Host.TrustScore * 0.1;
        return context.Host.TrustScore >= 96.0
            ? new ScoringContribution(hostScore, "Người tổ chức uy tín cao ⭐")
            : new ScoringContribution(hostScore);
    }
}
