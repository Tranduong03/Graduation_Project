using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.DTOs.Recommendation;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/users")]
public class UserController : BaseApiController
{
    private readonly IUserProfileService _userProfileService;
    private readonly IRecommendationService _recommendationService;

    public UserController(
        IUserProfileService userProfileService,
        IRecommendationService recommendationService)
    {
        _userProfileService = userProfileService;
        _recommendationService = recommendationService;
    }

    [HttpGet("profile")]
    [Authorize]
    public async Task<IActionResult> GetProfile()
    {
        var profile = await _userProfileService.GetUserProfileAsync(GetUserId());
        if (profile == null) return FailNotFound("Profile not found");
        return OkResponse(profile);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicProfile(Guid id)
    {
        var profile = await _userProfileService.GetPublicUserProfileAsync(id);
        if (profile == null) return FailNotFound("Không tìm thấy người dùng.");
        return OkResponse(profile);
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var profile = await _userProfileService.UpdateUserProfileAsync(GetUserId(), dto);
        return OkResponse(profile, "Cập nhật hồ sơ thành công!");
    }

    [HttpGet("recommendations/matches")]
    [Authorize]
    public async Task<IActionResult> GetMatchRecommendations()
    {
        var matches = await _recommendationService.GetMatchRecommendationsAsync(GetUserId());
        return OkResponse(matches);
    }

    [HttpGet("recommendations/teams")]
    [Authorize]
    public async Task<IActionResult> GetTeamRecommendations()
    {
        var teams = await _recommendationService.GetTeamRecommendationsAsync(GetUserId());
        return OkResponse(teams);
    }

    [HttpPost("quick-match")]
    [Authorize]
    public async Task<IActionResult> QuickMatch([FromBody] QuickMatchRequestDto dto)
    {
        var match = await _recommendationService.QuickMatchAsync(GetUserId(), dto);
        if (match == null) return Ok(new { isSuccess = true, message = "Không tìm thấy kèo đấu phù hợp theo yêu cầu.", data = (object?)null });
        return OkResponse(match, "Đã tìm thấy kèo đấu phù hợp!");
    }
}
