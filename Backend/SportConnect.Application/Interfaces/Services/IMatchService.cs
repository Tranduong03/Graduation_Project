using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SportConnect.Application.DTOs.Public;

namespace SportConnect.Application.Interfaces.Services;

public interface IMatchService
{
    Task<IEnumerable<MatchDto>> GetAllMatchesAsync(string? status);
    Task<IEnumerable<MatchDto>> GetAllMatchesAsync(string? status, Guid? viewerUserId, bool isAdmin = false);
    Task<IEnumerable<MatchDto>> GetMyMatchesAsync(Guid userId, string? status);
    Task<MatchDto?> GetMatchByIdAsync(Guid matchId);
    Task<MatchDto?> GetMatchByIdAsync(Guid matchId, Guid? viewerUserId, bool isAdmin = false);
    Task<MatchDto> CreateMatchAsync(Guid userId, CreateMatchDto dto);
    Task<MatchDto> UpdateMatchAsync(Guid matchId, Guid hostId, UpdateMatchDto dto);
    Task<bool> JoinMatchAsync(Guid matchId, Guid userId);
    Task<bool> ApproveJoinRequestAsync(Guid matchId, Guid hostId, Guid joinUserId);
    Task<bool> RejectJoinRequestAsync(Guid matchId, Guid hostId, Guid joinUserId);
    Task<bool> LeaveMatchAsync(Guid matchId, Guid userId);
    Task<bool> RemovePlayerAsync(Guid matchId, Guid hostId, Guid playerUserId);
    Task<bool> CompleteMatchAsync(Guid matchId, Guid hostId);
    Task<bool> CancelMatchAsync(Guid matchId, Guid hostId);
    Task<bool> UpdateAttendanceAsync(Guid matchId, Guid hostId, Guid playerUserId, string status);
    Task<MatchPlayerDto> AddExternalPlayerAsync(Guid matchId, Guid hostId, string playerName);
}
