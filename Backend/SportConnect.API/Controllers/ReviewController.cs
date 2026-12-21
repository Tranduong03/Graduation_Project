using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;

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

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> UpdateReview(Guid id, [FromBody] UpdateReviewDto dto)
    {
        var review = await _reviewService.UpdateReviewAsync(id, GetUserId(), dto);
        return OkResponse(review, "Cập nhật đánh giá thành công!");
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> DeleteReview(Guid id)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        await _reviewService.DeleteReviewAsync(id, GetUserId(), isAdmin);
        return OkMessage("Xóa đánh giá thành công!");
    }
}
