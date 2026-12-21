using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Team;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/teams")]
public class TeamController : BaseApiController
{
    private readonly ITeamService _teamService;

    public TeamController(ITeamService teamService)
    {
        _teamService = teamService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllTeams([FromQuery] string? sportType, [FromQuery] string? skillLevel)
    {
        var teams = await _teamService.GetAllTeamsAsync(sportType, skillLevel);
        return OkResponse(teams);
    }

    [HttpGet("my-teams")]
    [Authorize]
    public async Task<IActionResult> GetMyTeams()
    {
        var teams = await _teamService.GetUserTeamsAsync(GetUserId());
        return OkResponse(teams);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTeam(Guid id)
    {
        var team = await _teamService.GetTeamByIdAsync(id);
        if (team == null) return FailNotFound("Team not found");
        return OkResponse(team);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateTeam([FromBody] CreateTeamDto dto)
    {
        var team = await _teamService.CreateTeamAsync(GetUserId(), dto);
        return OkResponse(team, "Tạo đội/nhóm thành công!");
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateTeam(Guid id, [FromBody] UpdateTeamDto dto)
    {
        var team = await _teamService.UpdateTeamAsync(id, GetUserId(), dto);
        return OkResponse(team, "Cập nhật đội/nhóm thành công!");
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteTeam(Guid id)
    {
        await _teamService.DeleteTeamAsync(id, GetUserId());
        return OkMessage("Xóa đội/nhóm thành công!");
    }

    [HttpPost("{id}/join")]
    [Authorize]
    public async Task<IActionResult> JoinTeam(Guid id)
    {
        await _teamService.JoinTeamAsync(id, GetUserId());
        return OkMessage("Đã gửi yêu cầu tham gia đội/nhóm!");
    }

    [HttpPost("{id}/leave")]
    [Authorize]
    public async Task<IActionResult> LeaveTeam(Guid id)
    {
        await _teamService.LeaveTeamAsync(id, GetUserId());
        return OkMessage("Đã rời đội/nhóm thành công!");
    }

    [HttpPut("{id}/approve/{memberId}")]
    [Authorize]
    public async Task<IActionResult> ApproveMember(Guid id, Guid memberId)
    {
        await _teamService.ApproveMemberAsync(id, GetUserId(), memberId);
        return OkMessage("Đã duyệt thành viên thành công!");
    }

    [HttpPut("{id}/reject/{memberId}")]
    [Authorize]
    public async Task<IActionResult> RejectMember(Guid id, Guid memberId)
    {
        await _teamService.RejectMemberAsync(id, GetUserId(), memberId);
        return OkMessage("Đã từ chối yêu cầu gia nhập!");
    }
}
