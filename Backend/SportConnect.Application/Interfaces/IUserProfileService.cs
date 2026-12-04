using SportConnect.Application.DTOs.User;

namespace SportConnect.Application.Interfaces;

public interface IUserProfileService
{
    Task<UserProfileDto?> GetUserProfileAsync(Guid userId);
    Task<UserProfileDto> UpdateUserProfileAsync(Guid userId, UpdateProfileDto dto);
}
