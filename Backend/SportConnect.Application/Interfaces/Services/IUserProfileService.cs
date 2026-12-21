using SportConnect.Application.DTOs.User;

namespace SportConnect.Application.Interfaces.Services;

public interface IUserProfileService
{
    Task<UserProfileDto?> GetUserProfileAsync(Guid userId);
    Task<PublicUserProfileDto?> GetPublicUserProfileAsync(Guid userId);
    Task<UserProfileDto> UpdateUserProfileAsync(Guid userId, UpdateProfileDto dto);
}
