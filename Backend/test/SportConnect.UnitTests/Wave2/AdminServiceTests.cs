using FluentAssertions;
using Moq;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Services.Admin;

namespace SportConnect.UnitTests.Wave2;

public class AdminServiceTests
{
    [Fact]
    public async Task GetAllUsersAsync_MapsUsersAndRoleNamesFromRepository()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Username = "alice",
            FullName = "Alice",
            Email = "alice@test.com",
            Phone = "0901",
            AvatarUrl = "/icon/a.png",
            Status = true,
            TrustScore = 95,
            UserRoles = new List<UserRole>
            {
                new() { UserId = userId, Role = new Role { RoleName = AppRoles.Default } },
                new() { UserId = userId, Role = new Role { RoleName = AppRoles.Owner } }
            }
        };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetUsersPagedAsync("alice", 1, 20))
            .ReturnsAsync((new List<User> { user }, 1));

        var service = new AdminService(repo.Object);

        var (items, total) = await service.GetAllUsersAsync("alice", 1, 20);

        total.Should().Be(1);
        items.Should().ContainSingle();
        items[0].Id.Should().Be(userId);
        items[0].Username.Should().Be("alice");
        items[0].Roles.Should().BeEquivalentTo(new[] { AppRoles.Default, AppRoles.Owner });
    }

    [Fact]
    public async Task ApproveOwnerAsync_UpdatesProfileAddsOwnerRoleActivatesVenueAndAddsDefaultImages()
    {
        var userId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var profile = new OwnerProfile { UserId = userId, VerificationStatus = "Pending", OnboardingStatus = "Completed" };
        var venue = new Venue { Id = venueId, OwnerId = userId, Name = "V", Address = "A", Status = "PENDING_APPROVAL" };
        var addedImages = new List<VenueImage>();

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(userId)).ReturnsAsync(profile);
        repo.Setup(r => r.GetRoleByNameAsync(AppRoles.Owner)).ReturnsAsync((Role?)null);
        repo.Setup(r => r.UserHasRoleAsync(userId, It.IsAny<Guid>())).ReturnsAsync(false);
        repo.Setup(r => r.GetVenueByOwnerIdAsync(userId, "PENDING_APPROVAL")).ReturnsAsync(venue);
        repo.Setup(r => r.HasVenueImagesAsync(venueId)).ReturnsAsync(false);
        repo.Setup(r => r.AddVenueImagesAsync(It.IsAny<IEnumerable<VenueImage>>()))
            .Callback<IEnumerable<VenueImage>>(imgs => addedImages.AddRange(imgs))
            .Returns(Task.CompletedTask);

        var service = new AdminService(repo.Object);

        var result = await service.ApproveOwnerAsync(userId);

        result.Should().BeTrue();
        profile.VerificationStatus.Should().Be("Verified");
        venue.Status.Should().Be("ACTIVE");
        addedImages.Should().HaveCount(2);
        addedImages.Select(i => i.ImageUrl).Should().Contain(new[] { "/images/owner-default.webp", "/images/bg-default.webp" });
        repo.Verify(r => r.AddRoleAsync(It.Is<Role>(role => role.RoleName == AppRoles.Owner)), Times.Once);
        repo.Verify(r => r.AddUserRoleAsync(It.Is<UserRole>(ur => ur.UserId == userId)), Times.Once);
        repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RejectOwnerAsync_UpdatesProfileAndVenue_AndRejectsBlankReason()
    {
        var userId = Guid.NewGuid();
        var profile = new OwnerProfile { UserId = userId, VerificationStatus = "Pending" };
        var venue = new Venue { OwnerId = userId, Status = "PENDING_APPROVAL" };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(userId)).ReturnsAsync(profile);
        repo.Setup(r => r.GetVenueByOwnerIdAsync(userId, "PENDING_APPROVAL")).ReturnsAsync(venue);

        var service = new AdminService(repo.Object);

        await Assert.ThrowsAsync<BadRequestException>(() => service.RejectOwnerAsync(userId, "  "));

        var ok = await service.RejectOwnerAsync(userId, "Thiếu giấy phép");
        ok.Should().BeTrue();
        profile.VerificationStatus.Should().Be("Rejected");
        profile.RejectReason.Should().Be("Thiếu giấy phép");
        venue.Status.Should().Be("REJECTED");
        repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ToggleUserStatusAsync_ClearsRefreshToken_WhenDeactivatingUser()
    {
        var userId = Guid.NewGuid();
        var user = new User { Id = userId, Status = true, RefreshToken = "rt", RefreshTokenExpiry = DateTime.UtcNow.AddDays(1) };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetUserByIdAsync(userId, false)).ReturnsAsync(user);

        var service = new AdminService(repo.Object);

        var ok = await service.ToggleUserStatusAsync(userId);
        ok.Should().BeTrue();
        user.Status.Should().BeFalse();
        user.RefreshToken.Should().BeNull();
        user.RefreshTokenExpiry.Should().BeNull();
        repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateUserRolesAsync_PreservesDefaultRole_RemovesRevoked_AndAddsMissing()
    {
        var userId = Guid.NewGuid();
        var defaultRole = new Role { Id = Guid.NewGuid(), RoleName = AppRoles.Default };
        var ownerRole = new Role { Id = Guid.NewGuid(), RoleName = AppRoles.Owner };
        var adminRole = new Role { Id = Guid.NewGuid(), RoleName = AppRoles.Admin };

        var existingAdminUr = new UserRole { UserId = userId, RoleId = adminRole.Id, Role = adminRole };
        var existingDefaultUr = new UserRole { UserId = userId, RoleId = defaultRole.Id, Role = defaultRole };

        var user = new User
        {
            Id = userId,
            UserRoles = new List<UserRole> { existingDefaultUr, existingAdminUr }
        };

        var removed = new List<UserRole>();
        var added = new List<UserRole>();

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetUserByIdAsync(userId, true)).ReturnsAsync(user);
        repo.Setup(r => r.GetAllRolesAsync()).ReturnsAsync(new List<Role> { defaultRole, ownerRole, adminRole });
        repo.Setup(r => r.RemoveUserRolesAsync(It.IsAny<IEnumerable<UserRole>>()))
            .Callback<IEnumerable<UserRole>>(urs => removed.AddRange(urs))
            .Returns(Task.CompletedTask);
        repo.Setup(r => r.AddUserRoleAsync(It.IsAny<UserRole>()))
            .Callback<UserRole>(ur => added.Add(ur))
            .Returns(Task.CompletedTask);

        var service = new AdminService(repo.Object);

        var ok = await service.UpdateUserRolesAsync(userId, new List<string> { AppRoles.Owner });

        ok.Should().BeTrue();
        removed.Should().ContainSingle().Which.Should().BeSameAs(existingAdminUr);
        added.Should().ContainSingle().Which.RoleId.Should().Be(ownerRole.Id);
        repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetOwnerRequestsAsync_DetailAsync_And_GetRolesAsync_MapSafelyWithNullUsersAndVenues()
    {
        var userWithVenue = Guid.NewGuid();
        var userWithoutVenue = Guid.NewGuid();
        var venueId = Guid.NewGuid();

        var profiles = new List<OwnerProfile>
        {
            new() { UserId = userWithVenue, VerificationStatus = "Pending", OnboardingStatus = "Completed", User = new User { Id = userWithVenue, Username = "u1", Email = "u1@test.com", FullName = "U1", TrustScore = 98 } },
            new() { UserId = userWithoutVenue, VerificationStatus = "Pending", OnboardingStatus = "Completed", User = null! }
        };
        var venues = new List<Venue>
        {
            new() { Id = venueId, OwnerId = userWithVenue, Name = "Venue A", Address = "Addr A", Status = "PENDING_APPROVAL", OperatingStartHour = new TimeSpan(6, 30, 0), OperatingEndHour = new TimeSpan(22, 0, 0), SportTypes = new List<string> { "Cầu lông" }, VenueScale = 4 },
            new() { Id = Guid.NewGuid(), OwnerId = userWithVenue, Name = "Venue B", Address = "Addr B" }
        };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetCompletedOwnerProfilesAsync("Pending")).ReturnsAsync(profiles);
        repo.Setup(r => r.GetVenuesByOwnerIdsAsync(It.IsAny<IEnumerable<Guid>>())).ReturnsAsync(venues);
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(userWithVenue)).ReturnsAsync(profiles[0]);
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(userWithoutVenue)).ReturnsAsync(profiles[1]);
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(It.Is<Guid>(id => id != userWithVenue && id != userWithoutVenue))).ReturnsAsync((OwnerProfile?)null);
        repo.Setup(r => r.GetVenueByOwnerIdAsync(userWithVenue, null)).ReturnsAsync(venues[0]);
        repo.Setup(r => r.GetVenueByOwnerIdAsync(userWithoutVenue, null)).ReturnsAsync((Venue?)null);
        repo.Setup(r => r.GetVenueImageUrlsAsync(venueId)).ReturnsAsync(new List<string> { "/img/1.jpg" });
        repo.Setup(r => r.GetAllRolesAsync()).ReturnsAsync(new List<Role> { new() { RoleName = AppRoles.Admin, Description = "Admin" } });

        var service = new AdminService(repo.Object);

        var requests = await service.GetOwnerRequestsAsync("Pending");
        requests.Should().HaveCount(2);
        requests[0].VenueName.Should().Be("Venue A");
        requests[1].Username.Should().BeEmpty();
        requests[1].VenueName.Should().BeNull();

        var detail = await service.GetOwnerRequestDetailAsync(userWithVenue);
        detail!.VenueName.Should().Be("Venue A");
        detail.OperatingStartHour.Should().Be("06:30");
        detail.OperatingEndHour.Should().Be("22:00");
        detail.VenueImages.Should().ContainSingle().Which.Should().Be("/img/1.jpg");

        var detailNoUser = await service.GetOwnerRequestDetailAsync(userWithoutVenue);
        detailNoUser!.Username.Should().BeEmpty();
        detailNoUser.VenueId.Should().BeNull();

        var missingDetailEx = await Assert.ThrowsAsync<NotFoundException>(() => service.GetOwnerRequestDetailAsync(Guid.NewGuid()));
        missingDetailEx.ErrorCode.Should().Be(ErrorCodes.AdminRequestNotFound);

        var roles = await service.GetRolesAsync();
        roles.Should().ContainSingle(r => r.RoleName == AppRoles.Admin);
    }

    [Fact]
    public async Task AdminService_ThrowsNotFound_OnMissingRecords_AndHandlesIdempotentAndUnlockPaths()
    {
        var missingId = Guid.NewGuid();
        var existingUserId = Guid.NewGuid();
        var lockedUserId = Guid.NewGuid();
        var existingRole = new Role { Id = Guid.NewGuid(), RoleName = AppRoles.Owner };
        var existingVenue = new Venue { Id = Guid.NewGuid(), OwnerId = existingUserId, Status = "PENDING_APPROVAL" };
        var lockedUser = new User { Id = lockedUserId, Status = false, UserRoles = new List<UserRole>() };

        var repo = new Mock<IAdminRepository>();
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(missingId)).ReturnsAsync((OwnerProfile?)null);
        repo.Setup(r => r.GetUserByIdAsync(missingId, It.IsAny<bool>())).ReturnsAsync((User?)null);
        repo.Setup(r => r.GetOwnerProfileWithUserAsync(existingUserId)).ReturnsAsync(new OwnerProfile { UserId = existingUserId });
        repo.Setup(r => r.GetRoleByNameAsync(AppRoles.Owner)).ReturnsAsync(existingRole);
        repo.Setup(r => r.UserHasRoleAsync(existingUserId, existingRole.Id)).ReturnsAsync(true);
        repo.Setup(r => r.GetVenueByOwnerIdAsync(existingUserId, "PENDING_APPROVAL")).ReturnsAsync(existingVenue);
        repo.Setup(r => r.HasVenueImagesAsync(existingVenue.Id)).ReturnsAsync(true);
        repo.Setup(r => r.GetUserByIdAsync(lockedUserId, false)).ReturnsAsync(lockedUser);
        repo.Setup(r => r.GetUserByIdAsync(lockedUserId, true)).ReturnsAsync(lockedUser);
        repo.Setup(r => r.GetAllRolesAsync()).ReturnsAsync(new List<Role>());

        var service = new AdminService(repo.Object);

        (await Assert.ThrowsAsync<NotFoundException>(() => service.ApproveOwnerAsync(missingId))).ErrorCode.Should().Be(ErrorCodes.AdminOwnerProfileNotFound);
        (await Assert.ThrowsAsync<NotFoundException>(() => service.RejectOwnerAsync(missingId, "Valid reason"))).ErrorCode.Should().Be(ErrorCodes.AdminOwnerProfileNotFound);
        (await Assert.ThrowsAsync<NotFoundException>(() => service.ToggleUserStatusAsync(missingId))).ErrorCode.Should().Be(ErrorCodes.AuthUserNotFound);
        (await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateUserRolesAsync(missingId, new List<string> { AppRoles.Owner }))).ErrorCode.Should().Be(ErrorCodes.AuthUserNotFound);

        // Idempotent approve when role & venue images already exist
        await service.ApproveOwnerAsync(existingUserId);
        repo.Verify(r => r.AddRoleAsync(It.IsAny<Role>()), Times.Never);
        repo.Verify(r => r.AddUserRoleAsync(It.IsAny<UserRole>()), Times.Never);
        repo.Verify(r => r.AddVenueImagesAsync(It.IsAny<IEnumerable<VenueImage>>()), Times.Never);

        // Re-activate locked user
        await service.ToggleUserStatusAsync(lockedUserId);
        lockedUser.Status.Should().BeTrue();

        // UpdateUserRoles rejects unknown roles instead of creating them
        var invalidRoleEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateUserRolesAsync(lockedUserId, new List<string> { "  ", "Moderator" }));
        invalidRoleEx.ErrorCode.Should().Be(ErrorCodes.AdminInvalidRole);
        repo.Verify(r => r.AddRoleAsync(It.IsAny<Role>()), Times.Never);
    }
}
