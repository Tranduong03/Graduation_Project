using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Core.Constants;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = AppRoles.Admin)]
public class AdminController : ControllerBase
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
        return Ok(new { isSuccess = true, data = stats });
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
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var (items, total) = await _adminService.GetAllVenuesAsync(search, status, page, pageSize);
        return Ok(new
        {
            isSuccess = true,
            data = new
            {
                items,
                totalCount = total,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling((double)total / pageSize)
            }
        });
    }

    /// <summary>
    /// Xem chi tiết một cơ sở sân (dành cho Admin — xem được mọi trạng thái sân)
    /// </summary>
    [HttpGet("venues/{venueId:guid}")]
    public async Task<IActionResult> GetVenueDetail(Guid venueId)
    {
        var detail = await _adminService.GetVenueDetailAsync(venueId);
        return Ok(new { isSuccess = true, data = detail });
    }

    /// <summary>
    /// Bật / Tắt hoạt động của cơ sở sân (ACTIVE ↔ INACTIVE)
    /// </summary>
    [HttpPost("venues/{venueId:guid}/toggle-status")]
    public async Task<IActionResult> ToggleVenueStatus(Guid venueId)
    {
        var newStatus = await _adminService.ToggleVenueStatusAsync(venueId);
        var msg = newStatus == "ACTIVE"
            ? "Đã mở hoạt động cơ sở sân thành công."
            : "Đã tạm ngưng hoạt động cơ sở sân.";
        return Ok(new
        {
            isSuccess = true,
            data = new { id = venueId, status = newStatus },
            message = msg
        });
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
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var (items, total) = await _adminService.GetAllUsersAsync(search, page, pageSize);
        return Ok(new
        {
            isSuccess = true,
            data = new
            {
                items,
                totalCount = total,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling((double)total / pageSize)
            }
        });
    }

    /// <summary>
    /// Lấy danh sách yêu cầu nâng cấp Owner (lọc theo status)
    /// </summary>
    [HttpGet("owner-requests")]
    public async Task<IActionResult> GetOwnerRequests([FromQuery] string? status = null)
    {
        var requests = await _adminService.GetOwnerRequestsAsync(status);
        return Ok(new { isSuccess = true, data = requests });
    }

    /// <summary>
    /// Xem chi tiết một yêu cầu Owner
    /// </summary>
    [HttpGet("owner-requests/{userId:guid}")]
    public async Task<IActionResult> GetOwnerRequestDetail(Guid userId)
    {
        var detail = await _adminService.GetOwnerRequestDetailAsync(userId);
        if (detail == null)
            return NotFound(new { isSuccess = false, message = "Không tìm thấy yêu cầu." });

        return Ok(new { isSuccess = true, data = detail });
    }

    /// <summary>
    /// Phê duyệt yêu cầu Owner → gán Role Owner + kích hoạt Venue
    /// </summary>
    [HttpPost("owner-requests/{userId:guid}/approve")]
    public async Task<IActionResult> ApproveOwner(Guid userId)
    {
        await _adminService.ApproveOwnerAsync(userId);
        return Ok(new { isSuccess = true, message = "Đã phê duyệt thành công. Người dùng đã được cấp quyền Owner." });
    }

    /// <summary>
    /// Từ chối yêu cầu Owner
    /// </summary>
    [HttpPost("owner-requests/{userId:guid}/reject")]
    public async Task<IActionResult> RejectOwner(Guid userId, [FromBody] RejectOwnerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { isSuccess = false, message = "Vui lòng nhập lý do từ chối." });

        await _adminService.RejectOwnerAsync(userId, request.Reason);
        return Ok(new { isSuccess = true, message = "Đã từ chối yêu cầu." });
    }

    /// <summary>
    /// Khóa / Mở khóa tài khoản người dùng
    /// </summary>
    [HttpPost("users/{userId:guid}/toggle-status")]
    public async Task<IActionResult> ToggleUserStatus(Guid userId)
    {
        await _adminService.ToggleUserStatusAsync(userId);
        return Ok(new { isSuccess = true, message = "Đã thay đổi trạng thái tài khoản thành công." });
    }

    /// <summary>
    /// Cập nhật vai trò (roles) của người dùng
    /// </summary>
    [HttpPut("users/{userId:guid}/roles")]
    public async Task<IActionResult> UpdateUserRoles(Guid userId, [FromBody] UpdateUserRolesDto dto)
    {
        await _adminService.UpdateUserRolesAsync(userId, dto.Roles);
        return Ok(new { isSuccess = true, message = "Đã cập nhật phân quyền người dùng thành công." });
    }

    /// <summary>
    /// Lấy danh sách các vai trò (roles) trong hệ thống
    /// </summary>
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await _adminService.GetRolesAsync();
        return Ok(new { isSuccess = true, data = roles });
    }
}

public record RejectOwnerRequest(string Reason);

public class UpdateUserRolesDto
{
    public List<string> Roles { get; set; } = new();
}
