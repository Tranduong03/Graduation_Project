using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/reviews")]
public class ReviewController : BaseApiController
{
    private readonly IReviewService _reviewService;

    public ReviewController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet("venue/{venueId}")]
    public async Task<IActionResult> GetVenueReviews(Guid venueId)
    {
        var reviews = await _reviewService.GetVenueReviewsAsync(venueId);
        return OkResponse(reviews);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateReview([FromBody] CreateReviewDto dto)
    {
        var review = await _reviewService.CreateReviewAsync(GetUserId(), dto);
        return OkResponse(review, "Đánh giá thành công!");
    }
}
