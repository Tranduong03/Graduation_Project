
using SportConnect.Application.DTOs.User;
namespace SportConnect.Application.Interfaces.Services;

public interface IFavoriteVenueService
{
    Task<IEnumerable<FavoriteVenueDto>> GetFavoriteVenuesAsync(Guid userId);
    Task<bool> ToggleFavoriteAsync(Guid userId, Guid venueId);
    Task<bool> IsFavoriteAsync(Guid userId, Guid venueId);
}
