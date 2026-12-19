using SportConnect.Application.DTOs.Admin;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Admin;

public class AdminService : IAdminService
{
    private readonly IAdminRepository _adminRepository;

    public AdminService(IAdminRepository adminRepository)
    {
        _adminRepository = adminRepository;
    }

    public async Task<AdminDashboardStatsDto> GetDashboardStatsAsync()
    {
        return await _adminRepository.GetDashboardStatsAsync(VietnamTime.Now);
    }

    public async Task<(List<AdminVenueListItemDto> Items, int TotalCount)> GetAllVenuesAsync(
        string? search, string? status, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        return await _adminRepository.GetVenuesPagedAsync(search, status, page, pageSize);
    }

    public async Task<AdminVenueDetailDto> GetVenueDetailAsync(Guid venueId)
    {
        var detail = await _adminRepository.GetVenueDetailByIdAsync(venueId);
        if (detail == null)
        {
            throw new NotFoundException("Không tìm thấy thông tin cơ sở sân.", ErrorCodes.AdminVenueNotFound);
        }

        return detail;
    }

    public async Task<string> ToggleVenueStatusAsync(Guid venueId)
    {
        var venue = await _adminRepository.GetVenueByIdAsync(venueId);
        if (venue == null)
        {
            throw new NotFoundException("Không tìm thấy thông tin cơ sở sân.", ErrorCodes.AdminVenueNotFound);
        }

        if (string.Equals(venue.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            venue.Status = "INACTIVE";
        }
        else if (string.Equals(venue.Status, "INACTIVE", StringComparison.OrdinalIgnoreCase))
        {
            venue.Status = "ACTIVE";
        }
        else
        {
            throw new BadRequestException(
                $"Chỉ có thể bật/tắt cơ sở sân đang ở trạng thái ACTIVE hoặc INACTIVE (trạng thái hiện tại: '{venue.Status}'). Vui lòng xét duyệt tại mục Yêu cầu Owner.",
                ErrorCodes.AdminVenueInvalidStatusTransition);
        }

        await _adminRepository.SaveChangesAsync();
        return venue.Status;
    }

    public async Task<(List<UserListItemDto> Items, int TotalCount)> GetAllUsersAsync(
        string? search, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;

        var (users, total) = await _adminRepository.GetUsersPagedAsync(search, page, pageSize);

        var dtos = users.Select(u => new UserListItemDto
        {
            Id = u.Id,
            Username = u.Username,
            FullName = u.FullName,
            Email = u.Email,
            Phone = u.Phone,
            AvatarUrl = u.AvatarUrl,
            Status = u.Status,
            TrustScore = u.TrustScore,
            CreatedAt = u.CreatedAt,
            Roles = u.UserRoles
                .Where(ur => ur.Role != null)
                .Select(ur => ur.Role.RoleName)
                .ToList()
        }).ToList();

        return (dtos, total);
    }

    public async Task<List<OwnerRequestDto>> GetOwnerRequestsAsync(string? statusFilter)
    {
        var profiles = await _adminRepository.GetCompletedOwnerProfilesAsync(statusFilter);
        var venues = await _adminRepository.GetVenuesByOwnerIdsAsync(profiles.Select(p => p.UserId));
        var venueByOwner = venues
            .GroupBy(v => v.OwnerId)
            .ToDictionary(g => g.Key, g => g.First());

        return profiles.Select(op =>
        {
            venueByOwner.TryGetValue(op.UserId, out var venue);
            return new OwnerRequestDto
            {
                UserId = op.UserId,
                FullName = op.User?.FullName,
                Username = op.User?.Username ?? string.Empty,
                Email = op.User?.Email ?? string.Empty,
                AvatarUrl = op.User?.AvatarUrl,
                VerificationStatus = op.VerificationStatus,
                SubmittedAt = op.UpdatedAt,
                VenueName = venue?.Name,
                VenueAddress = venue?.Address
            };
        }).ToList();
    }

    public async Task<OwnerRequestDetailDto?> GetOwnerRequestDetailAsync(Guid userId)
    {
        var profile = await _adminRepository.GetOwnerProfileWithUserAsync(userId);
        if (profile == null)
        {
            throw new NotFoundException("Không tìm thấy thông tin yêu cầu của người dùng này.", ErrorCodes.AdminRequestNotFound);
        }

        var venue = await _adminRepository.GetVenueByOwnerIdAsync(userId);
        var venueImages = venue != null
            ? await _adminRepository.GetVenueImageUrlsAsync(venue.Id)
            : new List<string>();

        return new OwnerRequestDetailDto
        {
            UserId = profile.UserId,
            Username = profile.User?.Username ?? string.Empty,
            FullName = profile.User?.FullName,
            Email = profile.User?.Email ?? string.Empty,
            Phone = profile.User?.Phone,
            AvatarUrl = profile.User?.AvatarUrl,
            TrustScore = profile.User?.TrustScore ?? 0,
            UserCreatedAt = profile.User?.CreatedAt ?? default,

            VerificationStatus = profile.VerificationStatus,
            OnboardingStatus = profile.OnboardingStatus,
            RejectReason = profile.RejectReason,
            SubmittedAt = profile.UpdatedAt,
            DraftData = profile.DraftData,

            VenueId = venue?.Id,
            VenueName = venue?.Name,
            VenueAddress = venue?.Address,
            VenuePhone = venue?.ContactPhone,
            Description = venue?.Description,
            OperatingStartHour = venue?.OperatingStartHour.ToString(@"hh\:mm"),
            OperatingEndHour = venue?.OperatingEndHour.ToString(@"hh\:mm"),
            SportTypes = venue?.SportTypes ?? new List<string>(),
            VenueScale = venue?.VenueScale ?? 0,
            VenueStatus = venue?.Status,
            VenueImages = venueImages
        };
    }

    public async Task<bool> ApproveOwnerAsync(Guid userId)
    {
        var profile = await _adminRepository.GetOwnerProfileWithUserAsync(userId);
        if (profile == null)
        {
            throw new NotFoundException("Không tìm thấy hồ sơ yêu cầu làm chủ sân của người dùng.", ErrorCodes.AdminOwnerProfileNotFound);
        }

        profile.VerificationStatus = "Verified";
        profile.UpdatedAt = DateTime.UtcNow;

        var ownerRole = await _adminRepository.GetRoleByNameAsync(AppRoles.Owner);
        var createdNewRole = false;
        if (ownerRole == null)
        {
            ownerRole = new Role { RoleName = AppRoles.Owner, Description = "Chủ sân thể thao" };
            await _adminRepository.AddRoleAsync(ownerRole);
            createdNewRole = true;
        }

        if (createdNewRole || !await _adminRepository.UserHasRoleAsync(userId, ownerRole.Id))
        {
            await _adminRepository.AddUserRoleAsync(new UserRole
            {
                UserId = userId,
                RoleId = ownerRole.Id
            });
        }

        var venue = await _adminRepository.GetVenueByOwnerIdAsync(userId, "PENDING_APPROVAL");
        if (venue != null)
        {
            venue.Status = "ACTIVE";

            if (!await _adminRepository.HasVenueImagesAsync(venue.Id))
            {
                await _adminRepository.AddVenueImagesAsync(
                [
                    new VenueImage { VenueId = venue.Id, ImageUrl = "/images/owner-default.webp", ImageType = "Avatar" },
                    new VenueImage { VenueId = venue.Id, ImageUrl = "/images/bg-default.webp", ImageType = "Cover" }
                ]);
            }
        }

        await _adminRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RejectOwnerAsync(Guid userId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BadRequestException("Vui lòng cung cấp lý do từ chối.", ErrorCodes.AdminRejectReasonRequired);
        }

        var profile = await _adminRepository.GetOwnerProfileWithUserAsync(userId);
        if (profile == null)
        {
            throw new NotFoundException("Không tìm thấy hồ sơ yêu cầu làm chủ sân của người dùng.", ErrorCodes.AdminOwnerProfileNotFound);
        }

        profile.VerificationStatus = "Rejected";
        profile.RejectReason = reason;
        profile.UpdatedAt = DateTime.UtcNow;

        var venue = await _adminRepository.GetVenueByOwnerIdAsync(userId, "PENDING_APPROVAL");
        if (venue != null)
        {
            venue.Status = "REJECTED";
        }

        await _adminRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ToggleUserStatusAsync(Guid userId)
    {
        var user = await _adminRepository.GetUserByIdAsync(userId);
        if (user == null)
        {
            throw new NotFoundException("Không tìm thấy thông tin người dùng.", ErrorCodes.AuthUserNotFound);
        }

        user.Status = !user.Status;
        if (!user.Status)
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiry = null;
        }

        await _adminRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateUserRolesAsync(Guid userId, List<string> roleNames)
    {
        var user = await _adminRepository.GetUserByIdAsync(userId, includeRoles: true);
        if (user == null)
        {
            throw new NotFoundException("Không tìm thấy thông tin người dùng.", ErrorCodes.AuthUserNotFound);
        }

        var targetRoles = (roleNames ?? [])
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        // Bất kỳ tài khoản nào cũng cần có tối thiểu vai trò "Default"
        if (!targetRoles.Contains(AppRoles.Default))
        {
            targetRoles.Add(AppRoles.Default);
        }

        var rolesByName = (await _adminRepository.GetAllRolesAsync())
            .ToDictionary(r => r.RoleName, StringComparer.Ordinal);

        var rolesToRemove = user.UserRoles
            .Where(ur => ur.Role != null && !targetRoles.Contains(ur.Role.RoleName))
            .ToList();

        if (rolesToRemove.Count > 0)
        {
            await _adminRepository.RemoveUserRolesAsync(rolesToRemove);
        }

        foreach (var roleName in targetRoles)
        {
            if (!rolesByName.TryGetValue(roleName, out var roleEntity))
            {
                throw new BadRequestException(
                    $"Vai trò '{roleName}' không hợp lệ hoặc chưa được cấu hình.",
                    ErrorCodes.AdminInvalidRole);
            }

            var alreadyHas = user.UserRoles.Any(ur =>
                ur.RoleId == roleEntity.Id ||
                (ur.Role != null && ur.Role.RoleName == roleName));

            if (!alreadyHas)
            {
                await _adminRepository.AddUserRoleAsync(new UserRole
                {
                    UserId = userId,
                    RoleId = roleEntity.Id
                });
            }
        }

        await _adminRepository.SaveChangesAsync();
        return true;
    }

    public async Task<List<RoleDto>> GetRolesAsync()
    {
        var roles = await _adminRepository.GetAllRolesAsync();
        return roles.Select(r => new RoleDto
        {
            Id = r.Id,
            RoleName = r.RoleName,
            Description = r.Description
        }).ToList();
    }
}
