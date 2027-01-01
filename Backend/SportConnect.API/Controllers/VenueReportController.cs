using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.DTOs.Common;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;

namespace SportConnect.API.Controllers;

public class VenueReportController : BaseApiController
{
    private readonly IVenueReportService _reportService;

    public VenueReportController(IVenueReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Người dùng gửi báo cáo vi phạm sân hoặc góp ý chung cho hệ thống
    /// </summary>
    [HttpPost("/api/reports")]
    [Authorize]
    public async Task<IActionResult> CreateReport([FromBody] CreateVenueReportDto dto)
    {
        var result = await _reportService.CreateReportAsync(GetUserId(), dto);
        return OkResponse(result, "Gửi phản ánh/khiếu nại thành công! Admin sẽ sớm kiểm tra và phản hồi.");
    }

    /// <summary>
    /// Người dùng xem danh sách các báo cáo/góp ý mình đã gửi
    /// </summary>
    [HttpGet("/api/reports/me")]
    [Authorize]
    public async Task<IActionResult> GetMyReports()
    {
        var items = await _reportService.GetMyReportsAsync(GetUserId());
        return OkResponse(items);
    }

    /// <summary>
    /// Admin xem danh sách báo cáo/khiếu nại có phân trang và bộ lọc
    /// </summary>
    [HttpGet("/api/admin/reports")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAdminReports(
        [FromQuery] string? status = null,
        [FromQuery] string? category = null,
        [FromQuery] Guid? venueId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        (page, pageSize) = PagedResponse.Normalize(page, pageSize);
        var (items, total) = await _reportService.GetReportsPagedAsync(status, category, venueId, page, pageSize);
        return OkResponse(PagedResponse.Create(items, total, page, pageSize));
    }

    /// <summary>
    /// Admin cập nhật trạng thái xử lý báo cáo/khiếu nại và gửi phản hồi tới người gửi
    /// </summary>
    [HttpPatch("/api/admin/reports/{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ResolveReport(Guid id, [FromBody] ResolveVenueReportDto dto)
    {
        var result = await _reportService.ResolveReportAsync(id, GetUserId(), dto);
        return OkResponse(result, "Đã cập nhật trạng thái xử lý báo cáo.");
    }
}
