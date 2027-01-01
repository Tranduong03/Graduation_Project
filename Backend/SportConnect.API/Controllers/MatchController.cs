using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;

namespace SportConnect.API.Controllers;

[Route("api/matches")]
public class MatchController : BaseApiController
{
    private readonly IMatchService _matchService;

    public MatchController(IMatchService matchService)
    {
        _matchService = matchService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllMatches([FromQuery] string? status)
    {
        var matches = await _matchService.GetAllMatchesAsync(status, TryGetUserId(), User.IsInRole(AppRoles.Admin));
        return OkResponse(matches);
    }

    [HttpGet("my-matches")]
    [Authorize]
    public async Task<IActionResult> GetMyMatches([FromQuery] string? status)
    {
        var matches = await _matchService.GetMyMatchesAsync(GetUserId(), status);
        return OkResponse(matches);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetMatch(Guid id)
    {
        var match = await _matchService.GetMatchByIdAsync(id, TryGetUserId(), User.IsInRole(AppRoles.Admin));
        if (match == null) return FailNotFound("Match not found");
        return OkResponse(match);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateMatch([FromBody] CreateMatchDto dto)
    {
        var match = await _matchService.CreateMatchAsync(GetUserId(), dto);
        return OkResponse(match, "Tạo trận đấu thành công!");
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> UpdateMatch(Guid id, [FromBody] UpdateMatchDto dto)
    {
        var match = await _matchService.UpdateMatchAsync(id, GetUserId(), dto);
        return OkResponse(match, "Cập nhật trận đấu thành công!");
    }

    [HttpPost("{id}/join")]
    [Authorize]
    public async Task<IActionResult> JoinMatch(Guid id)
    {
        await _matchService.JoinMatchAsync(id, GetUserId());
        return OkMessage("Đã gửi yêu cầu tham gia trận đấu!");
    }

    [HttpPut("{id}/approve/{userId}")]
    [Authorize]
    public async Task<IActionResult> ApproveJoin(Guid id, Guid userId)
    {
        await _matchService.ApproveJoinRequestAsync(id, GetUserId(), userId);
        return OkMessage("Đã duyệt yêu cầu tham gia!");
    }

    [HttpPut("{id}/reject/{userId}")]
    [Authorize]
    public async Task<IActionResult> RejectJoin(Guid id, Guid userId)
    {
        await _matchService.RejectJoinRequestAsync(id, GetUserId(), userId);
        return OkMessage("Đã từ chối yêu cầu tham gia!");
    }

    [HttpPost("{id}/leave")]
    [Authorize]
    public async Task<IActionResult> LeaveMatch(Guid id)
    {
        await _matchService.LeaveMatchAsync(id, GetUserId());
        return OkMessage("Đã rời trận đấu thành công!");
    }

    [HttpDelete("{id:guid}/players/{userId:guid}")]
    [Authorize]
    public async Task<IActionResult> RemovePlayer(Guid id, Guid userId)
    {
        await _matchService.RemovePlayerAsync(id, GetUserId(), userId);
        return OkMessage("Đã xóa người chơi khỏi trận đấu!");
    }

    [HttpPut("{id:guid}/complete")]
    [Authorize]
    public async Task<IActionResult> CompleteMatch(Guid id)
    {
        await _matchService.CompleteMatchAsync(id, GetUserId());
        return OkMessage("Đã đánh dấu trận đấu hoàn tất!");
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> CancelMatch(Guid id)
    {
        await _matchService.CancelMatchAsync(id, GetUserId());
        return OkMessage("Đã hủy trận đấu thành công!");
    }

    [HttpPut("{id}/attendance/{userId}")]
    [Authorize]
    public async Task<IActionResult> UpdateAttendance(Guid id, Guid userId, [FromQuery] string status)
    {
        await _matchService.UpdateAttendanceAsync(id, GetUserId(), userId, status);
        return OkMessage($"Cập nhật trạng thái điểm danh thành công: {status}!");
    }

    [HttpPost("{id}/external-player")]
    [Authorize]
    public async Task<IActionResult> AddExternalPlayer(Guid id, [FromQuery] string playerName)
    {
        var result = await _matchService.AddExternalPlayerAsync(id, GetUserId(), playerName);
        return OkResponse(result, "Thêm thành viên ngoài thành công!");
    }
}
