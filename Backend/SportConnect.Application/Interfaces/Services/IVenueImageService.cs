using SportConnect.Application.DTOs.Owner;

namespace SportConnect.Application.Interfaces.Services;

public interface IVenueImageService
{
    Task<VenueImageDto> AddVenueImageAsync(Guid venueId, Guid ownerId, AddVenueImageDto dto);
    Task<bool> DeleteVenueImageAsync(Guid venueId, Guid ownerId, Guid imageId);
}
