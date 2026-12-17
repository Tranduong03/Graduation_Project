using SportConnect.Core.Entities;
using SportConnect.Application.DTOs.User;

namespace SportConnect.Application.Interfaces.Repositories;

public interface IFavoriteVenueRepository
{
    Task<IEnumerable<FavoriteVenueDto>> GetFavoriteVenuesAsync(Guid userId);
    Task<FavoriteVenue?> GetByUserAndVenueAsync(Guid userId, Guid venueId);
    Task<bool> IsFavoriteAsync(Guid userId, Guid venueId);
}
