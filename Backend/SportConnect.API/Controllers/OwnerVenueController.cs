using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Common;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;

namespace SportConnect.API.Controllers;

[Route("api/owner/venues")]
[Authorize(Roles = AppRoles.Owner)]
public class OwnerVenueController : BaseApiController
{
    private readonly IVenueManagementService _venueManagementService;
    private readonly IVenueImageService _venueImageService;
    private readonly ICourtManagementService _courtManagementService;
    private readonly IVenuePricingService _venuePricingService;
    private readonly ICourtBlockService _courtBlockService;

    public OwnerVenueController(
        IVenueManagementService venueManagementService,
        IVenueImageService venueImageService,
        ICourtManagementService courtManagementService,
        IVenuePricingService venuePricingService,
        ICourtBlockService courtBlockService)
    {
        _venueManagementService = venueManagementService;
        _venueImageService = venueImageService;
        _courtManagementService = courtManagementService;
        _venuePricingService = venuePricingService;
        _courtBlockService = courtBlockService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyVenues()
    {
        var venues = await _venueManagementService.GetMyVenuesAsync(GetUserId());
        return OkResponse(venues);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVenueDetail(Guid id)
    {
        var venue = await _venueManagementService.GetVenueDetailAsync(id, GetUserId());
        if (venue == null) return FailNotFound("Venue not found or access denied.");
        return OkResponse(venue);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateVenue(Guid id, [FromBody] UpdateVenueDto dto)
    {
        var venue = await _venueManagementService.UpdateVenueAsync(id, GetUserId(), dto);
        return OkResponse(venue, "Cập nhật thông tin cơ sở thành công.");
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateVenueStatus(Guid id, [FromBody] UpdateVenueStatusDto dto)
    {
        var venue = await _venueManagementService.UpdateVenueStatusAsync(id, GetUserId(), dto.Status);
        return OkResponse(venue, $"Cập nhật trạng thái cơ sở thành công ({venue.Status}).");
    }

    [HttpPatch("{id:guid}/booking-settings")]
    public async Task<IActionResult> UpdateOnlineBookingSetting(Guid id, [FromBody] UpdateOnlineBookingSettingDto dto)
    {
        var venue = await _venueManagementService.UpdateOnlineBookingSettingAsync(id, GetUserId(), dto.AllowOnlineBooking, dto.ZaloContact);
        return OkResponse(venue, venue.AllowOnlineBooking
            ? "Đã bật nhận đặt sân trực tuyến."
            : "Đã tắt đặt sân trực tuyến (khách vẫn xem được lịch trống).");
    }

    // --- Court Time Blocks Management ---

    [HttpGet("{id:guid}/blocks")]
    public async Task<IActionResult> GetCourtBlocks(Guid id, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
    {
        var blocks = await _courtBlockService.GetBlocksAsync(id, GetUserId(), from, to);
        return OkResponse(blocks);
    }

    [HttpPost("{id:guid}/blocks")]
    public async Task<IActionResult> CreateCourtBlock(Guid id, [FromBody] CreateCourtBlockDto dto)
    {
        var block = await _courtBlockService.CreateBlockAsync(id, GetUserId(), dto);
        return OkResponse(block, "Khóa khung giờ sân thành công.");
    }

    [HttpDelete("{id:guid}/blocks/{blockId:guid}")]
    public async Task<IActionResult> DeleteCourtBlock(Guid id, Guid blockId)
    {
        await _courtBlockService.DeleteBlockAsync(id, blockId, GetUserId());
        return OkMessage("Đã mở khóa khung giờ sân.");
    }

    // --- Venue Images Management ---

    [HttpPost("{id}/images")]
    public async Task<IActionResult> AddVenueImage(Guid id, [FromBody] AddVenueImageDto dto)
    {
        var img = await _venueImageService.AddVenueImageAsync(id, GetUserId(), dto);
        return OkResponse(img, "Thêm hình ảnh thành công.");
    }

    [HttpDelete("{id}/images/{imageId}")]
    public async Task<IActionResult> DeleteVenueImage(Guid id, Guid imageId)
    {
        await _venueImageService.DeleteVenueImageAsync(id, GetUserId(), imageId);
        return OkMessage("Xóa hình ảnh thành công.");
    }

    // --- Courts Management ---

    [HttpGet("{id}/courts")]
    public async Task<IActionResult> GetCourts(Guid id)
    {
        var courts = await _courtManagementService.GetCourtsAsync(id, GetUserId());
        return OkResponse(courts);
    }

    [HttpPost("{id}/courts")]
    public async Task<IActionResult> AddCourt(Guid id, [FromBody] CreateCourtDto dto)
    {
        var court = await _courtManagementService.AddCourtAsync(id, GetUserId(), dto);
        return OkResponse(court, "Thêm sân con thành công.");
    }

    [HttpPut("{id}/courts/{courtId}")]
    public async Task<IActionResult> UpdateCourt(Guid id, Guid courtId, [FromBody] UpdateCourtDto dto)
    {
        var court = await _courtManagementService.UpdateCourtAsync(id, courtId, GetUserId(), dto);
        return OkResponse(court, "Cập nhật trạng thái sân con thành công.");
    }

    [HttpDelete("{id}/courts/{courtId}")]
    public async Task<IActionResult> DeleteCourt(Guid id, Guid courtId)
    {
        var result = await _courtManagementService.DeleteCourtAsync(id, courtId, GetUserId());
        return Ok(new ApiResponse { IsSuccess = result, Message = "Xóa sân con thành công." });
    }

    // --- Pricing Rules Management ---

    [HttpGet("{id}/price-rules")]
    public async Task<IActionResult> GetPriceRules(Guid id)
    {
        var rules = await _venuePricingService.GetPriceRulesAsync(id, GetUserId());
        return OkResponse(rules);
    }

    [HttpPost("{id}/price-rules")]
    public async Task<IActionResult> UpsertPriceRules(Guid id, [FromBody] List<UpsertPriceRuleDto> dtos)
    {
        await _venuePricingService.UpsertPriceRulesAsync(id, GetUserId(), dtos);
        return OkMessage("Cập nhật bảng giá thành công.");
    }
}
