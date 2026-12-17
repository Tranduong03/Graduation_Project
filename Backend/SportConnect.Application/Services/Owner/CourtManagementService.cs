using SportConnect.Application.DTOs.Owner;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Owner;

public class CourtManagementService : ICourtManagementService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourtManagementService(IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CourtDto>> GetCourtsAsync(Guid venueId, Guid ownerId)
    {
        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var courts = await _unitOfWork.ReadRepository<Court>().FindAsync(c => c.VenueId == venueId);
        return courts.Select(MapToCourtDto).ToList();
    }

    public async Task<CourtDto> AddCourtAsync(Guid venueId, Guid ownerId, CreateCourtDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var venue = await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var sportType = dto.SportType;
        if (string.IsNullOrWhiteSpace(sportType))
        {
            sportType = venue.SportTypes?.FirstOrDefault() ?? string.Empty;
        }
        else
        {
            OwnerVenueAccessHelper.EnsureSportTypeSupported(venue, sportType);
        }

        var court = new Court
        {
            VenueId = venueId,
            CourtName = dto.CourtName,
            SportType = sportType,
            Status = string.IsNullOrWhiteSpace(dto.Status) ? "AVAILABLE" : dto.Status,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.WriteRepository<Court>().AddAsync(court);
        await _unitOfWork.CompleteAsync();

        return MapToCourtDto(court);
    }

    public async Task<CourtDto> UpdateCourtAsync(Guid venueId, Guid courtId, Guid ownerId, UpdateCourtDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var venue = await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(courtId);
        if (court == null || court.VenueId != venueId)
        {
            throw new NotFoundException("Court not found in this venue.", ErrorCodes.OwnerVenueCourtNotFound);
        }

        if (!string.IsNullOrWhiteSpace(dto.SportType))
        {
            OwnerVenueAccessHelper.EnsureSportTypeSupported(venue, dto.SportType);
            court.SportType = dto.SportType;
        }

        court.CourtName = dto.CourtName;
        court.Status = dto.Status;

        _unitOfWork.WriteRepository<Court>().Update(court);
        await _unitOfWork.CompleteAsync();

        return MapToCourtDto(court);
    }

    public async Task<bool> DeleteCourtAsync(Guid venueId, Guid courtId, Guid ownerId)
    {
        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var court = await _unitOfWork.Repository<Court>().GetByIdAsync(courtId);
        if (court == null || court.VenueId != venueId)
        {
            throw new NotFoundException("Court not found in this venue.", ErrorCodes.OwnerVenueCourtNotFound);
        }

        _unitOfWork.WriteRepository<Court>().Remove(court);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    private static CourtDto MapToCourtDto(Court court)
    {
        return new CourtDto
        {
            Id = court.Id,
            VenueId = court.VenueId,
            CourtName = court.CourtName,
            Status = court.Status,
            SportType = court.SportType
        };
    }
}
