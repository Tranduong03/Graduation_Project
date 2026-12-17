using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using MatchEntity = SportConnect.Core.Entities.Match;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Matches;

public class MatchGuestService : IMatchGuestService
{
    private readonly IUnitOfWork _unitOfWork;

    public MatchGuestService(IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
    }

    public async Task<MatchPlayerDto> AddExternalPlayerAsync(Guid matchId, Guid hostId, string playerName)
    {
        var match = await _unitOfWork.Repository<MatchEntity>().GetByIdAsync(matchId)
            ?? throw new NotFoundException("Match not found", ErrorCodes.MatchNotFound);

        if (match.HostId != hostId)
        {
            throw new ForbiddenException("Unauthorized", ErrorCodes.MatchUnauthorized);
        }

        if (match.Status == MatchStatuses.Cancelled)
        {
            throw new BadRequestException("Match is cancelled", ErrorCodes.MatchCancelled);
        }

        var activePlayersCount = await _unitOfWork.ReadRepository<MatchPlayer>().CountAsync(mp =>
            mp.MatchId == matchId &&
            (mp.Status == MatchStatuses.PlayerApproved ||
             mp.Status == MatchStatuses.PlayerAttended ||
             mp.Status == MatchStatuses.PlayerNoShow));

        if (activePlayersCount + 1 >= match.MaxPlayers)
        {
            throw new BadRequestException("Match is already full", ErrorCodes.MatchAlreadyFull);
        }

        var guestToken = Guid.NewGuid().ToString("N")[..8];
        var guestUser = new User
        {
            Id = Guid.NewGuid(),
            Username = $"guest_{guestToken}",
            Email = $"guest_{Guid.NewGuid():N}"[..14] + MatchStatuses.GuestEmailDomain,
            FullName = playerName ?? string.Empty,
            PasswordHash = string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.WriteRepository<User>().AddAsync(guestUser);

        var matchPlayer = new MatchPlayer
        {
            MatchId = matchId,
            UserId = guestUser.Id,
            Status = MatchStatuses.PlayerApproved,
            JoinedAt = DateTime.UtcNow
        };

        await _unitOfWork.WriteRepository<MatchPlayer>().AddAsync(matchPlayer);

        if (activePlayersCount + 2 >= match.MaxPlayers)
        {
            match.Status = MatchStatuses.Full;
            _unitOfWork.WriteRepository<MatchEntity>().Update(match);
        }

        await _unitOfWork.CompleteAsync();

        return new MatchPlayerDto
        {
            UserId = guestUser.Id,
            UserName = guestUser.FullName,
            Status = matchPlayer.Status,
            JoinedAt = matchPlayer.JoinedAt,
            IsGuest = true
        };
    }
}
