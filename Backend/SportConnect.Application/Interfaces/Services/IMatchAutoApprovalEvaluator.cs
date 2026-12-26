using SportConnect.Core.Entities;
using MatchEntity = SportConnect.Core.Entities.Match;

namespace SportConnect.Application.Interfaces.Services;

public sealed class MatchApprovalEvaluationResult
{
    public bool ShouldAutoApprove { get; init; }
    public bool ShouldRejectImmediately { get; init; }
    public string? Notes { get; init; }
}

public interface IMatchAutoApprovalEvaluator
{
    MatchApprovalEvaluationResult Evaluate(MatchEntity match, User applicant);
}
