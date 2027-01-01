using System.Text.Json;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using MatchEntity = SportConnect.Core.Entities.Match;

namespace SportConnect.Application.Services.Matches;

public class MatchAutoApprovalEvaluator : IMatchAutoApprovalEvaluator
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public MatchApprovalEvaluationResult Evaluate(MatchEntity match, User applicant)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(applicant);

        var mode = string.IsNullOrWhiteSpace(match.ApprovalMode)
            ? MatchApprovalModes.Manual
            : match.ApprovalMode.Trim().ToUpperInvariant();

        if (mode == MatchApprovalModes.Manual)
        {
            return new MatchApprovalEvaluationResult
            {
                ShouldAutoApprove = false,
                ShouldRejectImmediately = false,
                Notes = null
            };
        }

        if (mode == MatchApprovalModes.AutoAll)
        {
            return new MatchApprovalEvaluationResult
            {
                ShouldAutoApprove = true,
                ShouldRejectImmediately = false,
                Notes = "Tự động duyệt (chế độ duyệt tất cả)."
            };
        }

        var criteria = DeserializeCriteria(match.ApprovalCriteriaJson);
        if (criteria == null)
        {
            return new MatchApprovalEvaluationResult
            {
                ShouldAutoApprove = false,
                ShouldRejectImmediately = false,
                Notes = null
            };
        }

        var failedReasons = new List<string>();

        if (criteria.RequireGenderMatch &&
            !string.IsNullOrWhiteSpace(match.GenderPreference) &&
            !string.Equals(match.GenderPreference, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(applicant.Gender) ||
                !string.Equals(applicant.Gender.Trim(), match.GenderPreference.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                failedReasons.Add($"Chưa khớp giới tính yêu cầu ({match.GenderPreference})");
            }
        }

        if (criteria.RequireSkillMatch)
        {
            var targetCsv = ResolveAllowedLevelsForApplicant(match, applicant);
            if (!string.IsNullOrWhiteSpace(targetCsv) &&
                !SkillLevelScale.IsLevelAllowed(applicant.SportsLevel, targetCsv))
            {
                failedReasons.Add($"Trình độ '{applicant.SportsLevel ?? "Chưa cập nhật"}' chưa nằm trong nhóm yêu cầu ({targetCsv})");
            }
        }

        if (criteria.MinExperienceMonths.HasValue && criteria.MinExperienceMonths.Value > 0)
        {
            var exp = applicant.ExperienceMonths ?? 0;
            if (exp < criteria.MinExperienceMonths.Value)
            {
                failedReasons.Add($"Kinh nghiệm {exp} tháng < tối thiểu {criteria.MinExperienceMonths.Value} tháng");
            }
        }

        if (criteria.MinTrustScore.HasValue && criteria.MinTrustScore.Value > 0)
        {
            if (applicant.TrustScore < criteria.MinTrustScore.Value)
            {
                failedReasons.Add($"Điểm uy tín {applicant.TrustScore:0.#} < tối thiểu {criteria.MinTrustScore.Value:0.#}");
            }
        }

        if (criteria.MinCompletedMatches.HasValue && criteria.MinCompletedMatches.Value > 0)
        {
            if (applicant.CompletedMatchesCount < criteria.MinCompletedMatches.Value)
            {
                failedReasons.Add($"Số trận hoàn thành {applicant.CompletedMatchesCount} < tối thiểu {criteria.MinCompletedMatches.Value}");
            }
        }

        if (failedReasons.Count == 0)
        {
            return new MatchApprovalEvaluationResult
            {
                ShouldAutoApprove = true,
                ShouldRejectImmediately = false,
                Notes = "Đạt toàn bộ tiêu chí tự động duyệt."
            };
        }

        var summary = "Chưa đạt tiêu chí: " + string.Join("; ", failedReasons);
        return new MatchApprovalEvaluationResult
        {
            ShouldAutoApprove = false,
            ShouldRejectImmediately = !criteria.FallbackToManual,
            Notes = summary
        };
    }

    public static MatchApprovalCriteriaDto? DeserializeCriteria(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<MatchApprovalCriteriaDto>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static string ResolveAllowedLevelsForApplicant(MatchEntity match, User applicant)
    {
        var gender = applicant.Gender?.Trim().ToUpperInvariant();
        if (gender == "MALE" && !string.IsNullOrWhiteSpace(match.MaleSkillLevels))
        {
            return match.MaleSkillLevels;
        }
        if (gender == "FEMALE" && !string.IsNullOrWhiteSpace(match.FemaleSkillLevels))
        {
            return match.FemaleSkillLevels;
        }

        var combined = new[] { match.MaleSkillLevels, match.FemaleSkillLevels, match.SkillLevel }
            .Where(s => !string.IsNullOrWhiteSpace(s));
        return string.Join(", ", combined);
    }
}
