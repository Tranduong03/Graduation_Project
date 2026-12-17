using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Services.Admin;

namespace SportConnect.UnitTests.Characterization;

public class AdminRepositoryTests
{
    [Fact]
    public async Task ApproveOwnerAsync_UpdatesProfileAddsOwnerRoleActivatesVenueAndAddsDefaultImages()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Username = "owner1", Email = "o@test.com" });
        db.OwnerProfiles.Add(new OwnerProfile
        {
            UserId = userId,
            OnboardingStatus = "Completed",
            VerificationStatus = "Pending"
        });
        var venue = new Venue
        {
            OwnerId = userId,
            Name = "Sân mới",
            Address = "HCM",
            Status = "PENDING_APPROVAL"
        };
        db.Venues.Add(venue);
        await db.SaveChangesAsync();

        var service = new AdminService(new AdminRepository(db));
        var ok = await service.ApproveOwnerAsync(userId);

        ok.Should().BeTrue();
        var profile = await db.OwnerProfiles.FirstAsync(p => p.UserId == userId);
        profile.VerificationStatus.Should().Be("Verified");

        var updatedVenue = await db.Venues.FirstAsync(v => v.Id == venue.Id);
        updatedVenue.Status.Should().Be("ACTIVE");

        var images = await db.VenueImages.Where(i => i.VenueId == venue.Id).ToListAsync();
        images.Should().HaveCount(2);

        var roles = await db.UserRoles
            .Include(ur => ur.Role)
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role.RoleName)
            .ToListAsync();
        roles.Should().Contain(AppRoles.Owner);
    }

    [Fact]
    public async Task RejectOwnerAsync_SetsRejectedAndReasonAndRejectsVenue()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Username = "owner2", Email = "o2@test.com" });
        db.OwnerProfiles.Add(new OwnerProfile
        {
            UserId = userId,
            OnboardingStatus = "Completed",
            VerificationStatus = "Pending"
        });
        db.Venues.Add(new Venue { OwnerId = userId, Name = "V2", Address = "HN", Status = "PENDING_APPROVAL" });
        await db.SaveChangesAsync();

        var service = new AdminService(new AdminRepository(db));
        var ok = await service.RejectOwnerAsync(userId, "Thiếu giấy tờ");

        ok.Should().BeTrue();
        var profile = await db.OwnerProfiles.FirstAsync(p => p.UserId == userId);
        profile.VerificationStatus.Should().Be("Rejected");
        profile.RejectReason.Should().Be("Thiếu giấy tờ");
        (await db.Venues.FirstAsync(v => v.OwnerId == userId)).Status.Should().Be("REJECTED");
    }

    [Fact]
    public async Task UpdateUserRolesAsync_AlwaysPreservesDefaultRole()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var roleDefault = new Role { RoleName = AppRoles.Default };
        var roleOwner = new Role { RoleName = AppRoles.Owner };
        db.Roles.AddRange(roleDefault, roleOwner);
        db.Users.Add(new User { Id = userId, Username = "u", Email = "u@test.com" });
        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleDefault.Id });
        await db.SaveChangesAsync();

        var service = new AdminService(new AdminRepository(db));
        var ok = await service.UpdateUserRolesAsync(userId, new List<string> { AppRoles.Owner });

        ok.Should().BeTrue();
        var roleNames = await db.UserRoles
            .Where(ur => ur.UserId == userId)
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.RoleName)
            .ToListAsync();
        roleNames.Should().BeEquivalentTo(new[] { AppRoles.Default, AppRoles.Owner });

        var invalidEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateUserRolesAsync(userId, new List<string> { "Moderator" }));
        invalidEx.ErrorCode.Should().Be(ErrorCodes.AdminInvalidRole);
    }
}
