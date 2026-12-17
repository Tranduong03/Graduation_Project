using Microsoft.EntityFrameworkCore;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Interfaces.Repositories;

namespace SportConnect.Infrastructure.Persistence.Repositories;

public class FavoriteVenueRepository : IFavoriteVenueRepository
{
    private readonly MyDbContext _context;

    public FavoriteVenueRepository(MyDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<FavoriteVenueDto>> GetFavoriteVenuesAsync(Guid userId)
    {
        return await _context.FavoriteVenues
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new FavoriteVenueDto
            {
                VenueId = f.VenueId,
                VenueName = f.Venue.Name,
                Address = f.Venue.Address,
                ImageUrl = null, // Có thể join với bảng ảnh sau
                Rating = 5.0, // Hardcode tạm thời
                MinPrice = f.Venue.PriceRules.Any() ? f.Venue.PriceRules.Min(pr => pr.Price) : 0,
                AddedAt = f.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<FavoriteVenue?> GetByUserAndVenueAsync(Guid userId, Guid venueId)
    {
        return await _context.FavoriteVenues
            .FirstOrDefaultAsync(f => f.UserId == userId && f.VenueId == venueId);
    }

    public async Task<bool> IsFavoriteAsync(Guid userId, Guid venueId)
    {
        return await _context.FavoriteVenues
            .AsNoTracking()
            .AnyAsync(f => f.UserId == userId && f.VenueId == venueId);
    }
}
