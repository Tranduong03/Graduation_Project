using SportConnect.Application.DTOs.Admin;

namespace SportConnect.Application.Interfaces.Services;

public interface IAdminModerationService
{
    Task<(List<AdminBookingItemDto> Items, int TotalCount)> GetBookingsPagedAsync(
        string? search,
        string? status,
        Guid? venueId,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize);

    Task<bool> UpdateBookingStatusAsync(Guid bookingId, string status);

    Task<(List<AdminMatchItemDto> Items, int TotalCount)> GetMatchesPagedAsync(
        string? search,
        string? status,
        int page,
        int pageSize);

    Task<bool> CancelMatchAsync(Guid matchId);

    Task<(List<AdminTeamItemDto> Items, int TotalCount)> GetTeamsPagedAsync(
        string? search,
        string? sportType,
        int page,
        int pageSize);

    Task<bool> DeleteTeamAsync(Guid teamId);

    Task<(List<AdminReviewItemDto> Items, int TotalCount)> GetReviewsPagedAsync(
        string? search,
        Guid? venueId,
        int? minRating,
        int? maxRating,
        int page,
        int pageSize);

    Task<bool> DeleteReviewAsync(Guid reviewId);
}
