using FluentAssertions;
using Moq;
using SportConnect.Application.DTOs.User;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Wave2;

public class UserProfileServiceTests
{
    [Fact]
    public async Task GetAndUpdateUserProfile_WorksIndependentlyWithoutMatchOrScoringDependencies()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var user = new User
        {
            Username = "profile_user",
            Email = "profile@test.com",
            FullName = "Old Full Name",
            Phone = "0901234567",
            AvatarUrl = "/uploads/avatars/default-avatar.png",
            Height = 172,
            Weight = 66,
            FavPosition = "Quận 1",
            SportsLevel = "Cầu lông - Trung bình",
            PreferredSports = "[\"Cầu lông\"]",
            PreferredLocations = "[\"Quận 1\"]"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        IUserProfileService service = new UserProfileService(uow);

        var missing = await service.GetUserProfileAsync(Guid.NewGuid());
        missing.Should().BeNull();

        var loaded = await service.GetUserProfileAsync(user.Id);
        loaded.Should().NotBeNull();
        loaded!.Username.Should().Be("profile_user");
        loaded.Email.Should().Be("profile@test.com");
        loaded.Height.Should().Be(172);
        loaded.Weight.Should().Be(66);

        var updated = await service.UpdateUserProfileAsync(user.Id, new UpdateProfileDto
        {
            FullName = "New Full Name",
            Goals = "Nâng cao thể lực",
            Frequency = "3 buổi/tuần"
        });

        updated.FullName.Should().Be("New Full Name");
        updated.Goals.Should().Be("Nâng cao thể lực");
        updated.Frequency.Should().Be("3 buổi/tuần");
        // Unspecified nullable properties stay preserved
        updated.Phone.Should().Be("0901234567");
        updated.PreferredSports.Should().Be("[\"Cầu lông\"]");
    }

    [Fact]
    public async Task UpdateUserProfileAsync_ThrowsNotFoundOrArgumentNull_WhenInvalid()
    {
        var uowMock = new Mock<IUnitOfWork>();
        var userRepoMock = new Mock<IGenericRepository<User>>();
        userRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);
        uowMock.Setup(u => u.Repository<User>()).Returns(userRepoMock.Object);

        var service = new UserProfileService(uowMock.Object);

        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateUserProfileAsync(Guid.NewGuid(), new UpdateProfileDto { FullName = "X" }));
        ex.ErrorCode.Should().Be(ErrorCodes.AuthUserNotFound);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            service.UpdateUserProfileAsync(Guid.NewGuid(), null!));

        Assert.Throws<ArgumentNullException>(() => new UserProfileService(null!));
    }

    [Fact]
    public async Task UpdateUserProfileAsync_UpdatesAllFields_AndPersistsViaRepositoryAndUnitOfWork()
    {
        var userId = Guid.NewGuid();
        var existingUser = new User { Id = userId, Username = "u", Email = "u@t.com" };
        var userRepoMock = new Mock<IGenericRepository<User>>();
        userRepoMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(existingUser);

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<User>()).Returns(userRepoMock.Object);
        uowMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var service = new UserProfileService(uowMock.Object);
        var updated = await service.UpdateUserProfileAsync(userId, new UpdateProfileDto
        {
            FullName = "Tên Mới",
            Phone = "0987654321",
            Height = 178.5,
            Weight = 72.0,
            SpecialNotes = "Tay thuận trái",
            FavPosition = "Quận 3",
            SportsLevel = "Nâng cao",
            Goals = "Thi đấu",
            Frequency = "4 lần/tuần",
            PreferredSports = "[\"Tennis\"]",
            PreferredLocations = "[\"Quận 3\"]"
        });

        updated.FullName.Should().Be("Tên Mới");
        updated.Phone.Should().Be("0987654321");
        updated.Height.Should().Be(178.5);
        updated.Weight.Should().Be(72.0);
        updated.SpecialNotes.Should().Be("Tay thuận trái");
        updated.FavPosition.Should().Be("Quận 3");
        updated.SportsLevel.Should().Be("Nâng cao");
        updated.Goals.Should().Be("Thi đấu");
        updated.Frequency.Should().Be("4 lần/tuần");
        updated.PreferredSports.Should().Be("[\"Tennis\"]");
        updated.PreferredLocations.Should().Be("[\"Quận 3\"]");

        userRepoMock.Verify(r => r.Update(existingUser), Times.Once);
        uowMock.Verify(u => u.CompleteAsync(), Times.Once);
    }
}
