using SportConnect.Application.DTOs.Owner;

namespace SportConnect.Application.Interfaces.Services;

public interface ICourtBlockService
{
    Task<List<CourtBlockDto>> GetBlocksAsync(Guid venueId, Guid ownerId, DateTime? from = null, DateTime? to = null);
    Task<CourtBlockDto> CreateBlockAsync(Guid venueId, Guid ownerId, CreateCourtBlockDto dto);
    Task<bool> DeleteBlockAsync(Guid venueId, Guid blockId, Guid ownerId);
}
