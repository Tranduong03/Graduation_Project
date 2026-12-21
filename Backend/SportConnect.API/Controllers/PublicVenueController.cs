using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/public/venues")]
public class PublicVenueController : BaseApiController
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
        return OkResponse(venues);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetVenueDetail(Guid id)
    {
        var venue = await _publicVenueService.GetVenueDetailAsync(id);
        if (venue == null) return FailNotFound("Venue not found");
        return OkResponse(venue);
    }
}
