using System.Text.Json;
using Microsoft.Extensions.Logging;
using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using MatchEntity = SportConnect.Core.Entities.Match;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Matches;

public class MatchService : IMatchService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly IMatchGuestService _matchGuestService;
    private readonly ILogger<MatchService> _logger;
    private readonly IMatchAutoApprovalEvaluator _autoApprovalEvaluator;

    public MatchService(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        IMatchGuestService matchGuestService,
        ILogger<MatchService> logger,
        IMatchAutoApprovalEvaluator? autoApprovalEvaluator = null)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(notificationService);
        ArgumentNullException.ThrowIfNull(matchGuestService);
        ArgumentNullException.ThrowIfNull(logger);

        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _matchGuestService = matchGuestService;
        _logger = logger;
        _autoApprovalEvaluator = autoApprovalEvaluator ?? new MatchAutoApprovalEvaluator();
    }

    public Task<IEnumerable<MatchDto>> GetAllMatchesAsync(string? status) =>
        GetAllMatchesAsync(status, viewerUserId: null, isAdmin: false);

    public async Task<IEnumerable<MatchDto>> GetAllMatchesAsync(string? status, Guid? viewerUserId, bool isAdmin = false)
    {
        var matches = (string.IsNullOrEmpty(status)
            ? await _unitOfWork.ReadRepository<MatchEntity>().GetAllAsync()
            : await _unitOfWork.ReadRepository<MatchEntity>().FindAsync(m => m.Status == status))
            .ToList();

        return await MatchDtoMapper.MapToDtosAsync(_unitOfWork, matches, viewerUserId, isAdmin);
    }

    public async Task<IEnumerable<MatchDto>> GetMyMatchesAsync(Guid userId, string? status)
    {
        var playerEntries = await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.UserId == userId);
        var joinedMatchIds = playerEntries.Select(mp => mp.MatchId).ToHashSet();

        var matches = (await _unitOfWork.ReadRepository<MatchEntity>()
            .FindAsync(m => m.HostId == userId || joinedMatchIds.Contains(m.Id)))
            .ToList();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim();
            matches = matches
                .Where(m => string.Equals(m.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        matches = matches.OrderByDescending(m => m.CreatedAt).ToList();
        return await MatchDtoMapper.MapToDtosAsync(_unitOfWork, matches, viewerUserId: userId, isAdmin: false);
    }

    public Task<MatchDto?> GetMatchByIdAsync(Guid matchId) =>
        GetMatchByIdAsync(matchId, viewerUserId: null, isAdmin: false);

    public async Task<MatchDto?> GetMatchByIdAsync(Guid matchId, Guid? viewerUserId, bool isAdmin = false)
    {
        var match = await _unitOfWork.Repository<MatchEntity>().GetByIdAsync(matchId);
        return await MatchDtoMapper.MapToDtoAsync(_unitOfWork, match, viewerUserId, isAdmin);
    }

    public async Task<MatchDto> CreateMatchAsync(Guid userId, CreateMatchDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (dto.BookingId.HasValue && dto.BookingId.Value != Guid.Empty)
        {
            var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(dto.BookingId.Value)
                ?? throw new NotFoundException("Không tìm thấy lịch đặt sân này.", ErrorCodes.MatchBookingNotFound);

            if (booking.BookerId != userId)
            {
                throw new ForbiddenException("Chỉ người đặt sân mới có quyền tạo kèo đấu cho lịch này.", ErrorCodes.MatchOnlyBookerCanCreate);
            }

            if (string.Equals(booking.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase))
            {
                throw new BadRequestException("Không thể tạo kèo từ lịch đặt sân đã bị hủy.", ErrorCodes.BookingInvalidStatus);
            }

            var existingMatch = (await _unitOfWork.ReadRepository<MatchEntity>().FindAsync(m => m.BookingId == dto.BookingId.Value)).FirstOrDefault();
            if (existingMatch != null)
            {
                throw new BadRequestException("Lịch đặt sân này đã được tạo kèo đấu.", ErrorCodes.MatchAlreadyCreatedForBooking);
            }
        }

        var normalizedApprovalMode = MatchApprovalModes.IsValid(dto.ApprovalMode)
            ? dto.ApprovalMode.Trim().ToUpperInvariant()
            : MatchApprovalModes.Manual;

        var match = new MatchEntity
        {
            BookingId = dto.BookingId == Guid.Empty ? null : dto.BookingId,
            HostId = userId,
            Title = dto.Title,
            SkillLevel = dto.SkillLevel,
            MaxPlayers = dto.MaxPlayers,
            FeePerPlayer = dto.FeePerPlayer,
            Status = MatchStatuses.Open,
            ShowPlayerCount = dto.ShowPlayerCount,
            ApprovalMode = normalizedApprovalMode,
            ApprovalCriteriaJson = dto.ApprovalCriteria != null ? JsonSerializer.Serialize(dto.ApprovalCriteria) : null,
            CreatedAt = DateTime.UtcNow,
            CustomVenueName = dto.CustomVenueName,
            CustomCourtName = dto.CustomCourtName,
            CustomStartTime = dto.CustomStartTime,
            CustomEndTime = dto.CustomEndTime,
            SportType = dto.SportType,
            Province = dto.Province,
            District = dto.District,
            GoogleMapUrl = dto.GoogleMapUrl,
            CourtCount = dto.CourtCount,
            GenderPreference = dto.GenderPreference,
            MaleFee = dto.MaleFee,
            FemaleFee = dto.FemaleFee,
            FeeVariance = dto.FeeVariance,
            MaleSkillLevels = dto.MaleSkillLevels,
            FemaleSkillLevels = dto.FemaleSkillLevels,
            MaleSkillNotes = dto.MaleSkillNotes,
            FemaleSkillNotes = dto.FemaleSkillNotes
        };

        await _unitOfWork.WriteRepository<MatchEntity>().AddAsync(match);
        await _unitOfWork.CompleteAsync();

        return await GetMatchByIdAsync(match.Id, viewerUserId: userId, isAdmin: false)
            ?? throw new InvalidOperationException("Failed to retrieve created match");
    }

    public async Task<MatchDto> UpdateMatchAsync(Guid matchId, Guid hostId, UpdateMatchDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var match = await GetMatchOwnedByHostAsync(matchId, hostId);
        if (match.Status is MatchStatuses.Cancelled or MatchStatuses.Completed)
        {
            throw new BadRequestException("Không thể cập nhật kèo đấu đã hủy hoặc đã hoàn tất.", ErrorCodes.MatchCannotUpdateClosed);
        }

        var activePlayersCount = await _unitOfWork.ReadRepository<MatchPlayer>().CountAsync(mp =>
            mp.MatchId == matchId &&
            (mp.Status == MatchStatuses.PlayerApproved ||
             mp.Status == MatchStatuses.PlayerAttended ||
             mp.Status == MatchStatuses.PlayerNoShow));

        var currentTotalPlayers = activePlayersCount + 1; // +1 Host
        if (dto.MaxPlayers < 2 || dto.MaxPlayers < currentTotalPlayers)
        {
            throw new BadRequestException(
                "Số lượng người chơi tối đa không hợp lệ hoặc nhỏ hơn số người đã tham gia hiện tại.",
                ErrorCodes.MatchInvalidMaxPlayers);
        }

        match.Title = dto.Title;
        match.SkillLevel = dto.SkillLevel;
        match.MaxPlayers = dto.MaxPlayers;
        match.FeePerPlayer = dto.FeePerPlayer;
        match.SportType = dto.SportType;
        match.Province = dto.Province;
        match.District = dto.District;
        match.GoogleMapUrl = dto.GoogleMapUrl;
        match.CourtCount = dto.CourtCount;
        match.GenderPreference = dto.GenderPreference;
        match.MaleFee = dto.MaleFee;
        match.FemaleFee = dto.FemaleFee;
        match.FeeVariance = dto.FeeVariance;
        match.MaleSkillLevels = dto.MaleSkillLevels;
        match.FemaleSkillLevels = dto.FemaleSkillLevels;
        match.MaleSkillNotes = dto.MaleSkillNotes;
        match.FemaleSkillNotes = dto.FemaleSkillNotes;
        if (dto.ShowPlayerCount.HasValue)
        {
            match.ShowPlayerCount = dto.ShowPlayerCount.Value;
        }
        if (!string.IsNullOrWhiteSpace(dto.ApprovalMode) && MatchApprovalModes.IsValid(dto.ApprovalMode))
        {
            match.ApprovalMode = dto.ApprovalMode.Trim().ToUpperInvariant();
        }
        if (dto.ApprovalCriteria != null)
        {
            match.ApprovalCriteriaJson = JsonSerializer.Serialize(dto.ApprovalCriteria);
        }

        // Chỉ cho phép sửa địa điểm/thời gian tùy chỉnh nếu kèo không gắn với Booking cố định
        if (!match.BookingId.HasValue)
        {
            match.CustomVenueName = dto.CustomVenueName;
            match.CustomCourtName = dto.CustomCourtName;
            match.CustomStartTime = dto.CustomStartTime;
            match.CustomEndTime = dto.CustomEndTime;
        }

        match.Status = currentTotalPlayers >= match.MaxPlayers
            ? MatchStatuses.Full
            : MatchStatuses.Open;

        _unitOfWork.WriteRepository<MatchEntity>().Update(match);
        await _unitOfWork.CompleteAsync();

        return await GetMatchByIdAsync(match.Id, viewerUserId: hostId, isAdmin: false)
            ?? throw new InvalidOperationException("Failed to retrieve updated match");
    }

    public async Task<bool> JoinMatchAsync(Guid matchId, Guid userId)
    {
        var match = await _unitOfWork.Repository<MatchEntity>().GetByIdAsync(matchId)
            ?? throw new NotFoundException("Match not found", ErrorCodes.MatchNotFound);

        if (match.HostId == userId)
        {
            throw new BadRequestException("Host cannot join their own match", ErrorCodes.MatchHostCannotJoin);
        }

        if (match.Status != MatchStatuses.Open)
        {
            throw new BadRequestException("Match is no longer open", ErrorCodes.MatchNotOpen);
        }

        var existing = await _unitOfWork.ReadRepository<MatchPlayer>().FindAsync(mp => mp.MatchId == matchId && mp.UserId == userId);
        if (existing.Any())
        {
            throw new BadRequestException("Already applied to join this match", ErrorCodes.MatchAlreadyApplied);
        }

        var applicant = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        var eval = applicant != null
            ? _autoApprovalEvaluator.Evaluate(match, applicant)
            : new MatchApprovalEvaluationResult();

        if (eval.ShouldRejectImmediately)
        {
            throw new BadRequestException(
                eval.Notes ?? "Hồ sơ của bạn chưa đáp ứng đầy đủ tiêu chí tự duyệt của kèo đấu này.",
                ErrorCodes.MatchCriteriaNotMet);
        }

        var initialStatus = eval.ShouldAutoApprove
            ? MatchStatuses.PlayerApproved
            : MatchStatuses.PlayerPending;

        var matchPlayer = new MatchPlayer
        {
            MatchId = matchId,
            UserId = userId,
            Status = initialStatus,
            AutoApprovalNotes = eval.Notes,
            JoinedAt = DateTime.UtcNow
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _unitOfWork.AcquireAppLockAsync($"match:{matchId}");

            if (eval.ShouldAutoApprove)
            {
                var currentActiveCount = await _unitOfWork.ReadRepository<MatchPlayer>().CountAsync(mp =>
                    mp.MatchId == matchId &&
                    (mp.Status == MatchStatuses.PlayerApproved ||
                     mp.Status == MatchStatuses.PlayerAttended ||
                     mp.Status == MatchStatuses.PlayerNoShow));

                if (currentActiveCount + 1 >= match.MaxPlayers)
                {
                    throw new BadRequestException("Kèo đấu đã đủ thành viên.", ErrorCodes.MatchAlreadyFull);
                }
            }

            await _unitOfWork.WriteRepository<MatchPlayer>().AddAsync(matchPlayer);
            await _unitOfWork.CompleteAsync();

            if (eval.ShouldAutoApprove)
            {
                var activePlayersCount = await _unitOfWork.ReadRepository<MatchPlayer>().CountAsync(mp =>
                    mp.MatchId == matchId &&
                    (mp.Status == MatchStatuses.PlayerApproved ||
                     mp.Status == MatchStatuses.PlayerAttended ||
                     mp.Status == MatchStatuses.PlayerNoShow));

                if (activePlayersCount + 1 >= match.MaxPlayers)
                {
                    match.Status = MatchStatuses.Full;
                    _unitOfWork.WriteRepository<MatchEntity>().Update(match);
                    await _unitOfWork.CompleteAsync();
                }
            }

            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var applicantName = applicant?.FullName ?? applicant?.Username ?? "Một thành viên";
        if (eval.ShouldAutoApprove)
        {
            await TryNotifyAsync(
                match.HostId,
                matchId,
                "Thành viên mới đã được tự duyệt 🎉",
                $"{applicantName} đã tự động tham gia kèo '{match.Title}' của bạn.");
            await TryNotifyAsync(
                userId,
                matchId,
                "Tham gia kèo thành công 🎉",
                $"Bạn đã được tự động duyệt vào kèo '{match.Title}'!");
        }
        else
        {
            await TryNotifyAsync(
                match.HostId,
                matchId,
                "Yêu cầu tham gia kèo mới 🏸",
                $"{applicantName} đã gửi yêu cầu xin tham gia kèo '{match.Title}' của bạn.");
        }

        return true;
    }

    public async Task<bool> ApproveJoinRequestAsync(Guid matchId, Guid hostId, Guid joinUserId)
    {
        var match = await GetMatchOwnedByHostAsync(matchId, hostId);
        if (match.Status != MatchStatuses.Open)
        {
            throw new BadRequestException("Kèo đấu không còn ở trạng thái mở tuyển.", ErrorCodes.MatchNotOpen);
        }

        var matchPlayer = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.MatchId == matchId && mp.UserId == joinUserId))
            .FirstOrDefault()
            ?? throw new NotFoundException("Request not found", ErrorCodes.MatchRequestNotFound);

        if (matchPlayer.Status != MatchStatuses.PlayerPending)
        {
            throw new BadRequestException("Chỉ có thể duyệt yêu cầu đang ở trạng thái chờ duyệt.");
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _unitOfWork.AcquireAppLockAsync($"match:{matchId}");

            var activeBefore = await _unitOfWork.ReadRepository<MatchPlayer>().CountAsync(mp =>
                mp.MatchId == matchId &&
                (mp.Status == MatchStatuses.PlayerApproved ||
                 mp.Status == MatchStatuses.PlayerAttended ||
                 mp.Status == MatchStatuses.PlayerNoShow));

            if (activeBefore + 1 >= match.MaxPlayers)
            {
                throw new BadRequestException("Kèo đấu đã đủ thành viên.", ErrorCodes.MatchAlreadyFull);
            }

            matchPlayer.Status = MatchStatuses.PlayerApproved;
            _unitOfWork.WriteRepository<MatchPlayer>().Update(matchPlayer);
            await _unitOfWork.CompleteAsync();

            var activePlayersCount = await _unitOfWork.ReadRepository<MatchPlayer>().CountAsync(mp =>
                mp.MatchId == matchId &&
                (mp.Status == MatchStatuses.PlayerApproved ||
                 mp.Status == MatchStatuses.PlayerAttended ||
                 mp.Status == MatchStatuses.PlayerNoShow));

            if (activePlayersCount + 1 >= match.MaxPlayers)
            {
                match.Status = MatchStatuses.Full;
                _unitOfWork.WriteRepository<MatchEntity>().Update(match);
                await _unitOfWork.CompleteAsync();
            }

            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        await TryNotifyAsync(
            joinUserId,
            matchId,
            "Yêu cầu tham gia được DUYỆT 🎉",
            $"Yêu cầu tham gia kèo '{match.Title}' của bạn đã được host phê duyệt!");

        return true;
    }

    public async Task<bool> RejectJoinRequestAsync(Guid matchId, Guid hostId, Guid joinUserId)
    {
        var match = await GetMatchOwnedByHostAsync(matchId, hostId);
        var matchPlayer = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.MatchId == matchId && mp.UserId == joinUserId))
            .FirstOrDefault()
            ?? throw new NotFoundException("Request not found", ErrorCodes.MatchRequestNotFound);

        matchPlayer.Status = MatchStatuses.PlayerRejected;
        _unitOfWork.WriteRepository<MatchPlayer>().Update(matchPlayer);
        await _unitOfWork.CompleteAsync();

        await TryNotifyAsync(
            joinUserId,
            matchId,
            "Yêu cầu tham gia bị TỪ CHỐI ❌",
            $"Rất tiếc, yêu cầu tham gia kèo '{match.Title}' của bạn đã bị host từ chối.");

        return true;
    }

    public async Task<bool> LeaveMatchAsync(Guid matchId, Guid userId)
    {
        var match = await _unitOfWork.Repository<MatchEntity>().GetByIdAsync(matchId)
            ?? throw new NotFoundException("Match not found", ErrorCodes.MatchNotFound);

        if (match.HostId == userId)
        {
            throw new BadRequestException("Host cannot leave their own match. Use Cancel instead.", ErrorCodes.MatchHostCannotLeave);
        }

        var matchPlayer = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.MatchId == matchId && mp.UserId == userId))
            .FirstOrDefault()
            ?? throw new NotFoundException("You are not part of this match", ErrorCodes.MatchPlayerNotMember);

        var wasApproved = MatchStatuses.IsActiveParticipant(matchPlayer.Status);

        _unitOfWork.WriteRepository<MatchPlayer>().Remove(matchPlayer);
        await _unitOfWork.CompleteAsync();

        if (wasApproved && match.Status == MatchStatuses.Full)
        {
            match.Status = MatchStatuses.Open;
            _unitOfWork.WriteRepository<MatchEntity>().Update(match);
            await _unitOfWork.CompleteAsync();
        }

        var player = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        var playerName = player?.FullName ?? player?.Username ?? "Một người chơi";
        await TryNotifyAsync(
            match.HostId,
            matchId,
            "Người chơi rời kèo 🚪",
            $"{playerName} đã rời khỏi kèo '{match.Title}' của bạn.");

        return true;
    }

    public async Task<bool> RemovePlayerAsync(Guid matchId, Guid hostId, Guid playerUserId)
    {
        var match = await GetMatchOwnedByHostAsync(matchId, hostId);
        if (match.Status is MatchStatuses.Cancelled or MatchStatuses.Completed)
        {
            throw new BadRequestException("Không thể xóa người chơi khỏi kèo đấu đã hủy hoặc đã hoàn tất.", ErrorCodes.MatchCannotUpdateClosed);
        }

        var matchPlayer = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.MatchId == matchId && mp.UserId == playerUserId))
            .FirstOrDefault()
            ?? throw new NotFoundException("Player not found in this match", ErrorCodes.MatchPlayerNotFound);

        var wasActive = MatchStatuses.IsActiveParticipant(matchPlayer.Status);

        _unitOfWork.WriteRepository<MatchPlayer>().Remove(matchPlayer);
        await _unitOfWork.CompleteAsync();

        if (wasActive && match.Status == MatchStatuses.Full)
        {
            match.Status = MatchStatuses.Open;
            _unitOfWork.WriteRepository<MatchEntity>().Update(match);
            await _unitOfWork.CompleteAsync();
        }

        var removedUser = await _unitOfWork.Repository<User>().GetByIdAsync(playerUserId);
        if (removedUser != null && !MatchStatuses.IsGuestEmail(removedUser.Email))
        {
            await TryNotifyAsync(
                playerUserId,
                matchId,
                "Bạn đã bị xóa khỏi kèo đấu",
                $"Host đã xóa bạn khỏi danh sách tham gia kèo '{match.Title}'.");
        }

        return true;
    }

    public async Task<bool> CompleteMatchAsync(Guid matchId, Guid hostId)
    {
        var match = await GetMatchOwnedByHostAsync(matchId, hostId);

        if (match.Status == MatchStatuses.Cancelled)
        {
            throw new BadRequestException("Kèo đấu đã bị hủy.", ErrorCodes.MatchCancelled);
        }

        if (match.Status == MatchStatuses.Completed)
        {
            throw new BadRequestException("Kèo đấu này đã hoàn tất trước đó.", ErrorCodes.MatchAlreadyCompleted);
        }

        DateTime? effectiveStartTime = match.CustomStartTime;
        if (match.BookingId.HasValue)
        {
            var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(match.BookingId.Value);
            if (booking != null)
            {
                effectiveStartTime = booking.StartTime;
            }
        }

        if (effectiveStartTime.HasValue && effectiveStartTime.Value > VietnamTime.Now)
        {
            throw new BadRequestException(
                "Chưa đến giờ bắt đầu kèo đấu, không thể chốt hoàn tất sớm.",
                ErrorCodes.MatchAttendanceNotAllowed);
        }

        var matchPlayers = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.MatchId == matchId))
            .ToList();

        var participantIds = matchPlayers
            .Select(mp => mp.UserId)
            .Append(match.HostId)
            .Distinct()
            .ToList();

        var usersById = participantIds.Count == 0
            ? new Dictionary<Guid, User>()
            : (await _unitOfWork.ReadRepository<User>().FindAsync(u => participantIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);

        foreach (var mp in matchPlayers)
        {
            if (mp.Status == MatchStatuses.PlayerApproved)
            {
                mp.Status = MatchStatuses.PlayerAttended;
                _unitOfWork.WriteRepository<MatchPlayer>().Update(mp);
            }

            if (!usersById.TryGetValue(mp.UserId, out var user) || MatchStatuses.IsGuestEmail(user.Email))
            {
                continue;
            }

            if (mp.Status == MatchStatuses.PlayerAttended)
            {
                user.TrustScore = Math.Min(100.0, user.TrustScore + 2.0);
                user.CompletedMatchesCount += 1;
                _unitOfWork.WriteRepository<User>().Update(user);
            }
            else if (mp.Status == MatchStatuses.PlayerNoShow)
            {
                user.TrustScore = Math.Max(0.0, user.TrustScore - 10.0);
                user.NoShowCount += 1;
                _unitOfWork.WriteRepository<User>().Update(user);
            }
        }

        if (usersById.TryGetValue(match.HostId, out var hostUser))
        {
            hostUser.CompletedMatchesCount += 1;
            _unitOfWork.WriteRepository<User>().Update(hostUser);
        }

        match.Status = MatchStatuses.Completed;
        _unitOfWork.WriteRepository<MatchEntity>().Update(match);
        await _unitOfWork.CompleteAsync();

        return true;
    }

    public async Task<bool> CancelMatchAsync(Guid matchId, Guid hostId)
    {
        var match = await GetMatchOwnedByHostAsync(matchId, hostId);

        match.Status = MatchStatuses.Cancelled;
        _unitOfWork.WriteRepository<MatchEntity>().Update(match);

        var matchPlayers = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.MatchId == matchId))
            .ToList();

        // Chốt danh sách người chơi đủ điều kiện nhận thông báo TRƯỚC khi chuyển toàn bộ sang REJECTED
        var candidateNotifyUserIds = matchPlayers
            .Where(mp => MatchStatuses.ShouldNotifyOnMatchCancel(mp.Status))
            .Select(mp => mp.UserId)
            .Distinct()
            .ToList();

        foreach (var mp in matchPlayers)
        {
            mp.Status = MatchStatuses.PlayerRejected;
            _unitOfWork.WriteRepository<MatchPlayer>().Update(mp);
        }

        await _unitOfWork.CompleteAsync();

        if (candidateNotifyUserIds.Count > 0)
        {
            var candidateUsersById = (await _unitOfWork.ReadRepository<User>()
                .FindAsync(u => candidateNotifyUserIds.Contains(u.Id)))
                .ToDictionary(u => u.Id);

            foreach (var playerId in candidateNotifyUserIds)
            {
                if (candidateUsersById.TryGetValue(playerId, out var user) && MatchStatuses.IsGuestEmail(user.Email))
                {
                    continue;
                }

                await TryNotifyAsync(
                    playerId,
                    matchId,
                    "Kèo đấu bị HỦY ⚠️",
                    $"Kèo đấu '{match.Title}' do host đã bị hủy.");
            }
        }

        return true;
    }

    public async Task<bool> UpdateAttendanceAsync(Guid matchId, Guid hostId, Guid playerUserId, string status)
    {
        var match = await GetMatchOwnedByHostAsync(matchId, hostId);
        if (match.Status is MatchStatuses.Cancelled or MatchStatuses.Completed)
        {
            throw new BadRequestException(
                "Không thể điểm danh khi kèo đã hoàn tất hoặc đã hủy.",
                ErrorCodes.MatchAttendanceNotAllowed);
        }

        DateTime? effectiveStart = match.CustomStartTime;
        if (!effectiveStart.HasValue && match.BookingId.HasValue)
        {
            var linkedBooking = await _unitOfWork.Repository<Booking>().GetByIdAsync(match.BookingId.Value);
            effectiveStart = linkedBooking?.StartTime;
        }
        if (effectiveStart.HasValue && effectiveStart.Value > VietnamTime.Now)
        {
            throw new BadRequestException(
                "Không thể điểm danh trước khi kèo bắt đầu.",
                ErrorCodes.MatchAttendanceNotAllowed);
        }

        var matchPlayer = (await _unitOfWork.ReadRepository<MatchPlayer>()
            .FindAsync(mp => mp.MatchId == matchId && mp.UserId == playerUserId))
            .FirstOrDefault()
            ?? throw new NotFoundException("Player not found in this match", ErrorCodes.MatchPlayerNotFound);

        if (!MatchStatuses.IsActiveParticipant(matchPlayer.Status))
        {
            throw new BadRequestException("Only approved players can be checked in", ErrorCodes.MatchOnlyApprovedCheckIn);
        }

        if (!MatchStatuses.IsValidAttendanceStatus(status))
        {
            throw new BadRequestException("Invalid attendance status", ErrorCodes.MatchInvalidAttendanceStatus);
        }

        matchPlayer.Status = status;
        _unitOfWork.WriteRepository<MatchPlayer>().Update(matchPlayer);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public Task<MatchPlayerDto> AddExternalPlayerAsync(Guid matchId, Guid hostId, string playerName) =>
        _matchGuestService.AddExternalPlayerAsync(matchId, hostId, playerName);

    private async Task<MatchEntity> GetMatchOwnedByHostAsync(Guid matchId, Guid hostId)
    {
        var match = await _unitOfWork.Repository<MatchEntity>().GetByIdAsync(matchId)
            ?? throw new NotFoundException("Match not found", ErrorCodes.MatchNotFound);

        if (match.HostId != hostId)
        {
            throw new ForbiddenException("Unauthorized", ErrorCodes.MatchUnauthorized);
        }

        return match;
    }

    private async Task TryNotifyAsync(Guid userId, Guid matchId, string title, string message)
    {
        try
        {
            await _notificationService.CreateNotificationAsync(userId, title, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending notification for match {MatchId}", matchId);
        }
    }
}
