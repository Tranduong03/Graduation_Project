using SportConnect.Application.DTOs;
using SportConnect.Core.Entities;

namespace SportConnect.Application.Interfaces;

public interface IFavoriteVenueRepository
{
    Task<IEnumerable<FavoriteVenueDto>> GetFavoriteVenuesAsync(Guid userId);
    Task<FavoriteVenue?> GetByUserAndVenueAsync(Guid userId, Guid venueId);
    Task<bool> IsFavoriteAsync(Guid userId, Guid venueId);
}
