using SportConnect.Application.DTOs.Team;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Repositories;

namespace SportConnect.Application.Services.Teams;

/// <summary>
/// Gom chung logic ánh xạ Team sang TeamDto và batch-load dữ liệu thành viên/người tạo để tránh N+1 query.
/// </summary>
public static class TeamMapper
{
    public static async Task<TeamDto?> MapToDtoAsync(IUnitOfWork unitOfWork, Team? team)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);

        if (team == null)
        {
            return null;
        }

        var dtos = await MapToDtosAsync(unitOfWork, new[] { team });
        return dtos.FirstOrDefault();
    }

    public static async Task<List<TeamDto>> MapToDtosAsync(IUnitOfWork unitOfWork, IReadOnlyCollection<Team> teams)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(teams);

        if (teams.Count == 0)
        {
            return new List<TeamDto>();
        }

        var teamIds = teams.Select(t => t.Id).Distinct().ToList();
        var members = (await unitOfWork.ReadRepository<TeamMember>()
            .FindAsync(tm => teamIds.Contains(tm.TeamId)))
            .ToList();

        var userIds = teams.Select(t => t.CreatorId)
            .Concat(members.Select(m => m.UserId))
            .Distinct()
            .ToList();

        var usersById = userIds.Count == 0
            ? new Dictionary<Guid, User>()
            : (await unitOfWork.ReadRepository<User>().FindAsync(u => userIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);

        var membersByTeamId = members
            .GroupBy(m => m.TeamId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<TeamDto>(teams.Count);
        foreach (var team in teams)
        {
            usersById.TryGetValue(team.CreatorId, out var creator);
            var teamMembers = membersByTeamId.TryGetValue(team.Id, out var list)
                ? list
                : new List<TeamMember>();

            var memberDtos = teamMembers.Select(m =>
            {
                usersById.TryGetValue(m.UserId, out var memberUser);
                return new TeamMemberDto
                {
                    UserId = m.UserId,
                    UserName = memberUser?.FullName ?? memberUser?.Username ?? "Unknown Member",
                    UserAvatarUrl = memberUser?.AvatarUrl,
                    Role = m.Role,
                    Status = m.Status,
                    JoinedAt = m.JoinedAt
                };
            }).ToList();

            result.Add(new TeamDto
            {
                Id = team.Id,
                Name = team.Name,
                Description = team.Description,
                SportType = team.SportType,
                AvatarUrl = team.AvatarUrl,
                CreatorId = team.CreatorId,
                CreatorName = creator?.FullName ?? creator?.Username ?? "Unknown Creator",
                CreatedAt = team.CreatedAt,
                SkillLevel = team.SkillLevel,
                Location = team.Location,
                Status = team.Status,
                MemberCount = memberDtos.Count(m => m.Status == "APPROVED"),
                Members = memberDtos
            });
        }

        return result;
    }
}
