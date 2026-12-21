using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/favorite-venues")]
[Authorize]
public class FavoriteVenuesController : BaseApiController
{
    private readonly IFavoriteVenueService _favoriteVenueService;

    public FavoriteVenuesController(IFavoriteVenueService favoriteVenueService)
    {
        _favoriteVenueService = favoriteVenueService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyFavorites()
    {
        var userId = TryGetUserId();
        if (!userId.HasValue) return Unauthorized();

        var favorites = await _favoriteVenueService.GetFavoriteVenuesAsync(userId.Value);
        return OkResponse(favorites);
    }

    [HttpPost("{venueId}/toggle")]
    public async Task<IActionResult> ToggleFavorite(Guid venueId)
    {
        var userId = TryGetUserId();
        if (!userId.HasValue) return Unauthorized();

        var isFavorite = await _favoriteVenueService.ToggleFavoriteAsync(userId.Value, venueId);
        return OkResponse(new { isFavorite });
    }

    [HttpGet("{venueId}/check")]
    public async Task<IActionResult> CheckIsFavorite(Guid venueId)
    {
        var userId = TryGetUserId();
        if (!userId.HasValue) return Unauthorized();

        var isFavorite = await _favoriteVenueService.IsFavoriteAsync(userId.Value, venueId);
        return OkResponse(new { isFavorite });
    }
}
