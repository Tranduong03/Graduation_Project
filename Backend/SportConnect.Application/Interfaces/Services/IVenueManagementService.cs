using SportConnect.Application.DTOs.Owner;

namespace SportConnect.Application.Interfaces.Services;

public interface IVenueManagementService
{
    Task<IEnumerable<VenueDto>> GetMyVenuesAsync(Guid ownerId);
    Task<VenueDto?> GetVenueDetailAsync(Guid venueId, Guid ownerId);
    Task<VenueDto?> UpdateVenueAsync(Guid venueId, Guid ownerId, UpdateVenueDto dto);
    Task<VenueDto> UpdateVenueStatusAsync(Guid venueId, Guid ownerId, string status);
    Task<VenueDto> UpdateOnlineBookingSettingAsync(Guid venueId, Guid ownerId, bool allowOnlineBooking, string? zaloContact);
}
