using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Core.Constants;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/owner/venues")]
[ApiController]
[Authorize(Roles = AppRoles.Owner)]
public class OwnerVenueController : ControllerBase
{
    private readonly IVenueManagementService _venueManagementService;
    private readonly IVenueImageService _venueImageService;
    private readonly ICourtManagementService _courtManagementService;
    private readonly IVenuePricingService _venuePricingService;

    public OwnerVenueController(
        IVenueManagementService venueManagementService,
        IVenueImageService venueImageService,
        ICourtManagementService courtManagementService,
        IVenuePricingService venuePricingService)
    {
        _venueManagementService = venueManagementService;
        _venueImageService = venueImageService;
        _courtManagementService = courtManagementService;
        _venuePricingService = venuePricingService;
    }

    private Guid GetUserId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    [HttpGet]
    public async Task<IActionResult> GetMyVenues()
    {
        var venues = await _venueManagementService.GetMyVenuesAsync(GetUserId());
        return Ok(new { isSuccess = true, data = venues });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVenueDetail(Guid id)
    {
        var venue = await _venueManagementService.GetVenueDetailAsync(id, GetUserId());
        if (venue == null) return NotFound(new { isSuccess = false, message = "Venue not found or access denied." });
        return Ok(new { isSuccess = true, data = venue });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateVenue(Guid id, [FromBody] UpdateVenueDto dto)
    {
        var venue = await _venueManagementService.UpdateVenueAsync(id, GetUserId(), dto);
        return Ok(new { isSuccess = true, message = "Cập nhật thông tin cơ sở thành công.", data = venue });
    }

    // --- Venue Images Management ---

    [HttpPost("{id}/images")]
    public async Task<IActionResult> AddVenueImage(Guid id, [FromBody] AddVenueImageDto dto)
    {
        var img = await _venueImageService.AddVenueImageAsync(id, GetUserId(), dto);
        return Ok(new { isSuccess = true, message = "Thêm hình ảnh thành công.", data = img });
    }

    [HttpDelete("{id}/images/{imageId}")]
    public async Task<IActionResult> DeleteVenueImage(Guid id, Guid imageId)
    {
        await _venueImageService.DeleteVenueImageAsync(id, GetUserId(), imageId);
        return Ok(new { isSuccess = true, message = "Xóa hình ảnh thành công." });
    }

    // --- Courts Management ---

    [HttpGet("{id}/courts")]
    public async Task<IActionResult> GetCourts(Guid id)
    {
        var courts = await _courtManagementService.GetCourtsAsync(id, GetUserId());
        return Ok(new { isSuccess = true, data = courts });
    }

    [HttpPost("{id}/courts")]
    public async Task<IActionResult> AddCourt(Guid id, [FromBody] CreateCourtDto dto)
    {
        var court = await _courtManagementService.AddCourtAsync(id, GetUserId(), dto);
        return Ok(new { isSuccess = true, message = "Thêm sân con thành công.", data = court });
    }

    [HttpPut("{id}/courts/{courtId}")]
    public async Task<IActionResult> UpdateCourt(Guid id, Guid courtId, [FromBody] UpdateCourtDto dto)
    {
        var court = await _courtManagementService.UpdateCourtAsync(id, courtId, GetUserId(), dto);
        return Ok(new { isSuccess = true, message = "Cập nhật trạng thái sân con thành công.", data = court });
    }

    [HttpDelete("{id}/courts/{courtId}")]
    public async Task<IActionResult> DeleteCourt(Guid id, Guid courtId)
    {
        var result = await _courtManagementService.DeleteCourtAsync(id, courtId, GetUserId());
        return Ok(new { isSuccess = result, message = "Xóa sân con thành công." });
    }

    // --- Pricing Rules Management ---

    [HttpGet("{id}/pricerules")]
    public async Task<IActionResult> GetPriceRules(Guid id)
    {
        var rules = await _venuePricingService.GetPriceRulesAsync(id, GetUserId());
        return Ok(new { isSuccess = true, data = rules });
    }

    [HttpPost("{id}/pricerules")]
    public async Task<IActionResult> UpsertPriceRules(Guid id, [FromBody] List<UpsertPriceRuleDto> dtos)
    {
        await _venuePricingService.UpsertPriceRulesAsync(id, GetUserId(), dtos);
        return Ok(new { isSuccess = true, message = "Cập nhật bảng giá thành công." });
    }
}
