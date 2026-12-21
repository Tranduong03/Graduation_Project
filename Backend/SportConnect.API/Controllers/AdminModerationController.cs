using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Common;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;

namespace SportConnect.API.Controllers;

[Route("api/admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AdminModerationController : BaseApiController
{
    private readonly IAdminModerationService _moderationService;

    public AdminModerationController(IAdminModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    [HttpGet("bookings")]
    public async Task<IActionResult> GetBookings(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] Guid? venueId = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        (page, pageSize) = PagedResponse.Normalize(page, pageSize);
        var (items, total) = await _moderationService.GetBookingsPagedAsync(search, status, venueId, from, to, page, pageSize);
        return OkResponse(PagedResponse.Create(items, total, page, pageSize));
    }

    [HttpPut("bookings/{id:guid}/status")]
    public async Task<IActionResult> UpdateBookingStatus(Guid id, [FromBody] UpdateBookingStatusRequest req)
    {
        await _moderationService.UpdateBookingStatusAsync(id, req.Status);
        return OkMessage("Cập nhật trạng thái đơn đặt sân thành công.");
    }

    [HttpGet("matches")]
    public async Task<IActionResult> GetMatches(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        (page, pageSize) = PagedResponse.Normalize(page, pageSize);
        var (items, total) = await _moderationService.GetMatchesPagedAsync(search, status, page, pageSize);
        return OkResponse(PagedResponse.Create(items, total, page, pageSize));
    }

    [HttpDelete("matches/{id:guid}")]
    public async Task<IActionResult> CancelMatch(Guid id)
    {
        await _moderationService.CancelMatchAsync(id);
        return OkMessage("Đã hủy kèo đấu thành công.");
    }

    [HttpGet("teams")]
    public async Task<IActionResult> GetTeams(
        [FromQuery] string? search = null,
        [FromQuery] string? sportType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        (page, pageSize) = PagedResponse.Normalize(page, pageSize);
        var (items, total) = await _moderationService.GetTeamsPagedAsync(search, sportType, page, pageSize);
        return OkResponse(PagedResponse.Create(items, total, page, pageSize));
    }

    [HttpDelete("teams/{id:guid}")]
    public async Task<IActionResult> DeleteTeam(Guid id)
    {
        await _moderationService.DeleteTeamAsync(id);
        return OkMessage("Đã xóa đội/nhóm thành công.");
    }

    [HttpGet("reviews")]
    public async Task<IActionResult> GetReviews(
        [FromQuery] string? search = null,
        [FromQuery] Guid? venueId = null,
        [FromQuery] int? minRating = null,
        [FromQuery] int? maxRating = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        (page, pageSize) = PagedResponse.Normalize(page, pageSize);
        var (items, total) = await _moderationService.GetReviewsPagedAsync(search, venueId, minRating, maxRating, page, pageSize);
        return OkResponse(PagedResponse.Create(items, total, page, pageSize));
    }

    [HttpDelete("reviews/{id:guid}")]
    public async Task<IActionResult> DeleteReview(Guid id)
    {
        await _moderationService.DeleteReviewAsync(id);
        return OkMessage("Đã xóa đánh giá thành công.");
    }
}
