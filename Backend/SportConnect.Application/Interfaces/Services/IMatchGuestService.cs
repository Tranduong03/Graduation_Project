using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces.Services;

public interface IMatchGuestService
{
    Task<MatchPlayerDto> AddExternalPlayerAsync(Guid matchId, Guid hostId, string playerName);
}
