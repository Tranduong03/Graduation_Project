using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/public/venues")]
[ApiController]
public class PublicVenueController : ControllerBase
{
    private readonly IPublicVenueService _publicVenueService;

    public PublicVenueController(IPublicVenueService publicVenueService)
    {
        _publicVenueService = publicVenueService;
    }

    [HttpGet]
    public async Task<IActionResult> GetVenues([FromQuery] string? search)
    {
        var venues = await _publicVenueService.GetActiveVenuesAsync(search);
        return Ok(new { isSuccess = true, data = venues });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVenueDetail(Guid id)
    {
        var venue = await _publicVenueService.GetVenueDetailAsync(id);
        if (venue == null) return NotFound(new { isSuccess = false, message = "Venue not found" });
        return Ok(new { isSuccess = true, data = venue });
    }
}
