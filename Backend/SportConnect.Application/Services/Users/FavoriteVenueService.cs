using SportConnect.Core.Entities;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Users;

public class FavoriteVenueService : IFavoriteVenueService
{
    private readonly IFavoriteVenueRepository _favoriteVenueRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FavoriteVenueService(IFavoriteVenueRepository favoriteVenueRepository, IUnitOfWork unitOfWork)
    {
        _favoriteVenueRepository = favoriteVenueRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<FavoriteVenueDto>> GetFavoriteVenuesAsync(Guid userId)
    {
        return await _favoriteVenueRepository.GetFavoriteVenuesAsync(userId);
    }

    public async Task<bool> ToggleFavoriteAsync(Guid userId, Guid venueId)
    {
        var existing = await _favoriteVenueRepository.GetByUserAndVenueAsync(userId, venueId);
        var writeRepo = _unitOfWork.WriteRepository<FavoriteVenue>();

        if (existing != null)
        {
            writeRepo.Remove(existing);
            await _unitOfWork.CompleteAsync();
            return false;
        }

        await writeRepo.AddAsync(new FavoriteVenue
        {
            UserId = userId,
            VenueId = venueId,
            CreatedAt = DateTime.UtcNow
        });
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> IsFavoriteAsync(Guid userId, Guid venueId)
    {
        return await _favoriteVenueRepository.IsFavoriteAsync(userId, venueId);
    }
}
