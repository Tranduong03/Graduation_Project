using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces;

public interface IMatchGuestService
{
    Task<MatchPlayerDto> AddExternalPlayerAsync(Guid matchId, Guid hostId, string playerName);
}
