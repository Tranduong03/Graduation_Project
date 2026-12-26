using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.DTOs.Common;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;

namespace SportConnect.API.Controllers;

[Route("api/admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AdminController : BaseApiController
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>
    /// Lấy số liệu thống kê tổng quan cho trang Dashboard Admin
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetDashboardStats()
    {
        var stats = await _adminService.GetDashboardStatsAsync();
        return OkResponse(stats);
    }

    /// <summary>
    /// Lấy danh sách tất cả cơ sở sân (mọi trạng thái, có phân trang & lọc)
    /// </summary>
    [HttpGet("venues")]
    public async Task<IActionResult> GetAllVenues(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        (page, pageSize) = PagedResponse.Normalize(page, pageSize);

        var (items, total) = await _adminService.GetAllVenuesAsync(search, status, page, pageSize);
        return OkResponse(PagedResponse.Create(items, total, page, pageSize));
    }

    /// <summary>
    /// Xem chi tiết một cơ sở sân (dành cho Admin — xem được mọi trạng thái sân)
    /// </summary>
    [HttpGet("venues/{venueId:guid}")]
    public async Task<IActionResult> GetVenueDetail(Guid venueId)
    {
        var detail = await _adminService.GetVenueDetailAsync(venueId);
        return OkResponse(detail);
    }

    /// <summary>
    /// Cập nhật trạng thái cơ sở sân (hỗ trợ ACTIVE / INACTIVE / SUSPENDED kèm lý do, hoặc toggle nhanh khi không truyền body)
    /// </summary>
    [HttpPatch("venues/{venueId:guid}/status")]
    public async Task<IActionResult> UpdateOrToggleVenueStatus(Guid venueId, [FromBody] UpdateVenueStatusDto? dto = null)
    {
        if (dto != null && !string.IsNullOrWhiteSpace(dto.Status))
        {
            var result = await _adminService.UpdateVenueStatusAsync(venueId, GetUserId(), dto);
            var statusMsg = result.Status switch
            {
                VenueStatuses.Suspended => "Đã đình chỉ cơ sở sân và gửi thông báo tới khách hàng cùng chủ sân.",
                VenueStatuses.Active => "Đã kích hoạt/gỡ đình chỉ cơ sở sân thành công.",
                _ => "Đã cập nhật trạng thái cơ sở sân thành công."
            };
            return OkResponse(result, statusMsg);
        }

        var newStatus = await _adminService.ToggleVenueStatusAsync(venueId);
        var msg = newStatus == "ACTIVE"
            ? "Đã mở hoạt động cơ sở sân thành công."
            : "Đã tạm ngưng hoạt động cơ sở sân.";
        return OkResponse(new { id = venueId, status = newStatus }, msg);
    }

    /// <summary>
    /// Lấy danh sách tất cả người dùng (có phân trang và tìm kiếm)
    /// </summary>
    [HttpGet("users")]
    public async Task<IActionResult> GetAllUsers(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        (page, pageSize) = PagedResponse.Normalize(page, pageSize);

        var (items, total) = await _adminService.GetAllUsersAsync(search, page, pageSize);
        return OkResponse(PagedResponse.Create(items, total, page, pageSize));
    }

    /// <summary>
    /// Lấy danh sách yêu cầu nâng cấp Owner (lọc theo status)
    /// </summary>
    [HttpGet("owner-requests")]
    public async Task<IActionResult> GetOwnerRequests([FromQuery] string? status = null)
    {
        var requests = await _adminService.GetOwnerRequestsAsync(status);
        return OkResponse(requests);
    }

    /// <summary>
    /// Xem chi tiết một yêu cầu Owner
    /// </summary>
    [HttpGet("owner-requests/{userId:guid}")]
    public async Task<IActionResult> GetOwnerRequestDetail(Guid userId)
    {
        var detail = await _adminService.GetOwnerRequestDetailAsync(userId);
        if (detail == null)
            return FailNotFound("Không tìm thấy yêu cầu.");

        return OkResponse(detail);
    }

    /// <summary>
    /// Phê duyệt yêu cầu Owner → gán Role Owner + kích hoạt Venue
    /// </summary>
    [HttpPost("owner-requests/{userId:guid}/approve")]
    public async Task<IActionResult> ApproveOwner(Guid userId)
    {
        await _adminService.ApproveOwnerAsync(userId, GetUserId());
        return OkMessage("Đã phê duyệt thành công. Người dùng đã được cấp quyền Owner.");
    }

    /// <summary>
    /// Từ chối yêu cầu Owner
    /// </summary>
    [HttpPost("owner-requests/{userId:guid}/reject")]
    public async Task<IActionResult> RejectOwner(Guid userId, [FromBody] RejectOwnerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return FailBadRequest("Vui lòng nhập lý do từ chối.");

        await _adminService.RejectOwnerAsync(userId, request.Reason, GetUserId());
        return OkMessage("Đã từ chối yêu cầu.");
    }

    /// <summary>
    /// Khóa / Mở khóa tài khoản người dùng
    /// </summary>
    [HttpPatch("users/{userId:guid}/status")]
    public async Task<IActionResult> ToggleUserStatus(Guid userId)
    {
        await _adminService.ToggleUserStatusAsync(userId);
        return OkMessage("Đã thay đổi trạng thái tài khoản thành công.");
    }

    /// <summary>
    /// Cập nhật vai trò (roles) của người dùng
    /// </summary>
    [HttpPut("users/{userId:guid}/roles")]
    public async Task<IActionResult> UpdateUserRoles(Guid userId, [FromBody] UpdateUserRolesDto dto)
    {
        await _adminService.UpdateUserRolesAsync(userId, dto.Roles);
        return OkMessage("Đã cập nhật phân quyền người dùng thành công.");
    }

    /// <summary>
    /// Lấy danh sách các vai trò (roles) trong hệ thống
    /// </summary>
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await _adminService.GetRolesAsync();
        return OkResponse(roles);
    }
}

public record RejectOwnerRequest(string Reason);

public class UpdateUserRolesDto
{
    public List<string> Roles { get; set; } = new();
}
