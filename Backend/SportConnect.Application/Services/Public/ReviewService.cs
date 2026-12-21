using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Public;

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _unitOfWork;

    public ReviewService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<ReviewDto>> GetVenueReviewsAsync(Guid venueId)
    {
        var reviews = await _unitOfWork.Repository<Review>().FindAsync(r => r.VenueId == venueId);
        var userIds = reviews.Select(r => r.UserId).ToHashSet();
        
        var users = (await _unitOfWork.Repository<User>().FindAsync(u => userIds.Contains(u.Id)))
            .ToDictionary(u => u.Id);

        return reviews.Select(r =>
        {
            users.TryGetValue(r.UserId, out var user);
            return new ReviewDto
            {
                Id = r.Id,
                VenueId = r.VenueId,
                UserId = r.UserId,
                UserName = user?.FullName ?? user?.Username ?? "Unknown",
                UserAvatar = user?.AvatarUrl,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            };
        }).OrderByDescending(r => r.CreatedAt).ToList();
    }

    public async Task<ReviewDto> CreateReviewAsync(Guid userId, CreateReviewDto dto)
    {
        if (dto.Rating < 1 || dto.Rating > 5)
            throw new BadRequestException("Rating must be between 1 and 5.", ErrorCodes.ReviewInvalidRating);

        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(dto.BookingId);
        if (booking == null)
            throw new NotFoundException("Booking not found.", ErrorCodes.ReviewBookingNotFound);
            
        if (booking.BookerId != userId)
            throw new ForbiddenException("You can only review your own bookings.", ErrorCodes.ReviewOwnBookingOnly);
            
        if (booking.Status != "CONFIRMED") // Meaning completed/played
            throw new BadRequestException("You can only review completed/confirmed bookings.", ErrorCodes.ReviewConfirmedBookingOnly);

        var existingReview = await _unitOfWork.Repository<Review>().FindAsync(r => r.BookingId == dto.BookingId);
        if (existingReview.Any())
            throw new BadRequestException("You have already reviewed this booking.", ErrorCodes.ReviewAlreadyExists);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(booking.CourtId);
        if (court == null) throw new NotFoundException("Court not found.", ErrorCodes.BookingCourtNotFound);

        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(court.VenueId);
        if (venue == null) throw new NotFoundException("Venue not found.", ErrorCodes.BookingVenueNotFound);

        var review = new Review
        {
            UserId = userId,
            VenueId = venue.Id,
            BookingId = dto.BookingId,
            Rating = dto.Rating,
            Comment = dto.Comment,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Review>().AddAsync(review);
        
        // Update Venue AverageRating and ReviewCount
        var allReviews = (await _unitOfWork.Repository<Review>().FindAsync(r => r.VenueId == venue.Id)).ToList();
        allReviews.Add(review); // Include the new one in calculation

        venue.ReviewCount = allReviews.Count;
        venue.AverageRating = Math.Round(allReviews.Average(r => r.Rating), 1);
        _unitOfWork.Repository<Venue>().Update(venue);

        await _unitOfWork.CompleteAsync();

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);

        return new ReviewDto
        {
            Id = review.Id,
            VenueId = review.VenueId,
            UserId = review.UserId,
            UserName = user?.FullName ?? user?.Username ?? "Unknown",
            UserAvatar = user?.AvatarUrl,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };
    }

    public async Task<ReviewDto> UpdateReviewAsync(Guid reviewId, Guid userId, UpdateReviewDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (dto.Rating < 1 || dto.Rating > 5)
            throw new BadRequestException("Rating must be between 1 and 5.", ErrorCodes.ReviewInvalidRating);

        var review = await _unitOfWork.Repository<Review>().GetByIdAsync(reviewId)
            ?? throw new NotFoundException("Không tìm thấy đánh giá.", ErrorCodes.ReviewNotFound);

        if (review.UserId != userId)
            throw new ForbiddenException("Bạn không có quyền sửa đánh giá này.", ErrorCodes.ReviewForbidden);

        review.Rating = dto.Rating;
        review.Comment = dto.Comment;
        _unitOfWork.Repository<Review>().Update(review);
        await _unitOfWork.CompleteAsync();

        await RecalculateVenueRatingAsync(review.VenueId);

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        return new ReviewDto
        {
            Id = review.Id,
            VenueId = review.VenueId,
            UserId = review.UserId,
            UserName = user?.FullName ?? user?.Username ?? "Unknown",
            UserAvatar = user?.AvatarUrl,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };
    }

    public async Task<bool> DeleteReviewAsync(Guid reviewId, Guid requesterId, bool isAdmin)
    {
        var review = await _unitOfWork.Repository<Review>().GetByIdAsync(reviewId)
            ?? throw new NotFoundException("Không tìm thấy đánh giá.", ErrorCodes.ReviewNotFound);

        if (!isAdmin && review.UserId != requesterId)
            throw new ForbiddenException("Bạn không có quyền xóa đánh giá này.", ErrorCodes.ReviewForbidden);

        var venueId = review.VenueId;
        _unitOfWork.Repository<Review>().Remove(review);
        await _unitOfWork.CompleteAsync();

        await RecalculateVenueRatingAsync(venueId);
        return true;
    }

    private async Task RecalculateVenueRatingAsync(Guid venueId)
    {
        var venue = await _unitOfWork.Repository<Venue>().GetByIdAsync(venueId);
        if (venue == null) return;

        var allReviews = (await _unitOfWork.Repository<Review>().FindAsync(r => r.VenueId == venueId)).ToList();
        venue.ReviewCount = allReviews.Count;
        venue.AverageRating = allReviews.Count == 0
            ? 0
            : Math.Round(allReviews.Average(r => r.Rating), 1);

        _unitOfWork.Repository<Venue>().Update(venue);
        await _unitOfWork.CompleteAsync();
    }
}
