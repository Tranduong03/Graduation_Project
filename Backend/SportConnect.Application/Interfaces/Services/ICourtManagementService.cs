using SportConnect.Application.DTOs.Owner;

namespace SportConnect.Application.Interfaces.Services;

public interface ICourtManagementService
{
    Task<IEnumerable<CourtDto>> GetCourtsAsync(Guid venueId, Guid ownerId);
    Task<CourtDto> AddCourtAsync(Guid venueId, Guid ownerId, CreateCourtDto dto);
    Task<CourtDto> UpdateCourtAsync(Guid venueId, Guid courtId, Guid ownerId, UpdateCourtDto dto);
    Task<bool> DeleteCourtAsync(Guid venueId, Guid courtId, Guid ownerId);
}
