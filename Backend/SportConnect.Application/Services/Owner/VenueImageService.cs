using SportConnect.Application.DTOs.Owner;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Owner;

public class VenueImageService : IVenueImageService
{
    private readonly IUnitOfWork _unitOfWork;

    public VenueImageService(IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
    }

    public async Task<VenueImageDto> AddVenueImageAsync(Guid venueId, Guid ownerId, AddVenueImageDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var venueImage = new VenueImage
        {
            VenueId = venueId,
            ImageUrl = dto.ImageUrl,
            ImageType = string.IsNullOrWhiteSpace(dto.ImageType) ? "Gallery" : dto.ImageType
        };

        await _unitOfWork.WriteRepository<VenueImage>().AddAsync(venueImage);
        await _unitOfWork.CompleteAsync();

        return new VenueImageDto
        {
            Id = venueImage.Id,
            ImageUrl = venueImage.ImageUrl,
            ImageType = venueImage.ImageType
        };
    }

    public async Task<bool> DeleteVenueImageAsync(Guid venueId, Guid ownerId, Guid imageId)
    {
        await OwnerVenueAccessHelper.EnsureVenueOwnershipAsync(_unitOfWork, venueId, ownerId);

        var image = await _unitOfWork.Repository<VenueImage>().GetByIdAsync(imageId);
        if (image == null || image.VenueId != venueId)
        {
            throw new NotFoundException("Image not found in this venue.", ErrorCodes.OwnerVenueImageNotFound);
        }

        _unitOfWork.WriteRepository<VenueImage>().Remove(image);
        await _unitOfWork.CompleteAsync();

        return true;
    }
}
