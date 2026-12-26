using SportConnect.Application.DTOs.User;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Core.Utilities;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Users;

public class UserProfileService : IUserProfileService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPhoneBookingLinker? _phoneBookingLinker;

    public UserProfileService(IUnitOfWork unitOfWork, IPhoneBookingLinker? phoneBookingLinker = null)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);
        _unitOfWork = unitOfWork;
        _phoneBookingLinker = phoneBookingLinker;
    }

    public async Task<UserProfileDto?> GetUserProfileAsync(Guid userId)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        return user == null ? null : MapToProfileDto(user);
    }

    public async Task<PublicUserProfileDto?> GetPublicUserProfileAsync(Guid userId)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user == null || !user.Status || MatchStatuses.IsGuestEmail(user.Email))
        {
            return null;
        }

        return new PublicUserProfileDto
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            AvatarUrl = user.AvatarUrl,
            TrustScore = user.TrustScore,
            FavPosition = user.FavPosition,
            SportsLevel = user.SportsLevel,
            PreferredSports = user.PreferredSports,
            PreferredLocations = user.PreferredLocations,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<UserProfileDto> UpdateUserProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId)
            ?? throw new NotFoundException("User not found.", ErrorCodes.AuthUserNotFound);

        var wasPhoneEmpty = string.IsNullOrWhiteSpace(user.Phone);
        string? firstTimeNormalizedPhone = null;

        if (dto.FullName != null) user.FullName = dto.FullName;
        if (dto.Phone != null)
        {
            var normalizedPhone = PhoneNormalizer.Normalize(dto.Phone);
            if (!wasPhoneEmpty && string.IsNullOrEmpty(normalizedPhone))
            {
                throw new BadRequestException("Không thể xóa số điện thoại đã liên kết khỏi tài khoản.");
            }
            if (!string.IsNullOrEmpty(normalizedPhone))
            {
                var userRepo = _unitOfWork.Repository<User>();
                var existingOwnerId = _phoneBookingLinker != null
                    ? await _phoneBookingLinker.FindUserIdByPhoneAsync(normalizedPhone)
                    : (userRepo == null
                        ? null
                        : (await userRepo.FindAsync(u => u.Id != userId && u.Phone == normalizedPhone))
                            ?.Select(u => (Guid?)u.Id)
                            .FirstOrDefault());

                if (existingOwnerId.HasValue && existingOwnerId.Value != userId)
                {
                    throw new BadRequestException(
                        "Số điện thoại này đã được sử dụng bởi tài khoản khác.",
                        ErrorCodes.AuthPhoneAlreadyInUse);
                }

                if (wasPhoneEmpty)
                {
                    firstTimeNormalizedPhone = normalizedPhone;
                }
            }
            user.Phone = normalizedPhone;
        }
        if (dto.Height != null) user.Height = dto.Height;
        if (dto.Weight != null) user.Weight = dto.Weight;
        if (dto.SpecialNotes != null) user.SpecialNotes = dto.SpecialNotes;
        if (dto.FavPosition != null) user.FavPosition = dto.FavPosition;
        if (dto.SportsLevel != null)
        {
            user.SportsLevel = SkillLevelScale.NormalizeSingle(dto.SportsLevel) ?? dto.SportsLevel;
        }
        if (dto.Gender != null) user.Gender = string.IsNullOrWhiteSpace(dto.Gender) ? null : dto.Gender.Trim().ToUpperInvariant();
        if (dto.ExperienceMonths.HasValue) user.ExperienceMonths = Math.Max(0, dto.ExperienceMonths.Value);
        if (dto.SelfRatedScore.HasValue) user.SelfRatedScore = dto.SelfRatedScore.Value;
        if (dto.Goals != null) user.Goals = dto.Goals;
        if (dto.Frequency != null) user.Frequency = dto.Frequency;
        if (dto.PreferredSports != null) user.PreferredSports = dto.PreferredSports;
        if (dto.PreferredLocations != null) user.PreferredLocations = dto.PreferredLocations;

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        if (_phoneBookingLinker != null && !string.IsNullOrEmpty(firstTimeNormalizedPhone))
        {
            await _phoneBookingLinker.LinkUnclaimedRecordsForUserAsync(user.Id, firstTimeNormalizedPhone);
        }

        return MapToProfileDto(user);
    }

    private static UserProfileDto MapToProfileDto(User user)
    {
        return new UserProfileDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            AvatarUrl = user.AvatarUrl,
            Height = user.Height,
            Weight = user.Weight,
            SpecialNotes = user.SpecialNotes,
            FavPosition = user.FavPosition,
            SportsLevel = user.SportsLevel,
            Goals = user.Goals,
            Frequency = user.Frequency,
            PreferredSports = user.PreferredSports,
            PreferredLocations = user.PreferredLocations,
            Gender = user.Gender,
            ExperienceMonths = user.ExperienceMonths,
            SelfRatedScore = user.SelfRatedScore,
            TrustScore = user.TrustScore,
            NoShowCount = user.NoShowCount,
            CompletedMatchesCount = user.CompletedMatchesCount
        };
    }
}
