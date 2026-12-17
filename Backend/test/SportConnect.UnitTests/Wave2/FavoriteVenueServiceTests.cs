using FluentAssertions;
using Moq;
using SportConnect.Core.Entities;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Wave2;

public class FavoriteVenueServiceTests
{
    [Fact]
    public async Task ToggleFavoriteAsync_AddsViaWriteRepositoryWithoutGuidRepo_AndRemovesWhenExisting()
    {
        var userId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        FavoriteVenue? added = null;
        var existing = new FavoriteVenue { UserId = userId, VenueId = venueId };

        var favRepoMock = new Mock<IFavoriteVenueRepository>();
        favRepoMock.SetupSequence(r => r.GetByUserAndVenueAsync(userId, venueId))
            .ReturnsAsync((FavoriteVenue?)null)
            .ReturnsAsync(existing);

        var writeRepoMock = new Mock<IWriteRepository<FavoriteVenue>>();
        writeRepoMock.Setup(r => r.AddAsync(It.IsAny<FavoriteVenue>()))
            .Callback<FavoriteVenue>(fv => added = fv)
            .Returns(Task.CompletedTask);

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.WriteRepository<FavoriteVenue>()).Returns(writeRepoMock.Object);
        uowMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var service = new FavoriteVenueService(favRepoMock.Object, uowMock.Object);

        // Add
        (await service.ToggleFavoriteAsync(userId, venueId)).Should().BeTrue();
        added.Should().NotBeNull();
        added!.UserId.Should().Be(userId);
        added.VenueId.Should().Be(venueId);
        uowMock.Verify(u => u.CompleteAsync(), Times.Once);

        // Remove
        (await service.ToggleFavoriteAsync(userId, venueId)).Should().BeFalse();
        writeRepoMock.Verify(r => r.Remove(existing), Times.Once);
        uowMock.Verify(u => u.CompleteAsync(), Times.Exactly(2));
        uowMock.Verify(u => u.Repository<FavoriteVenue>(), Times.Never);
    }

    [Fact]
    public async Task GetFavoriteVenuesAsync_And_IsFavoriteAsync_DelegateToIFavoriteVenueRepositoryWithoutDbContext()
    {
        var userId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var expectedList = new List<FavoriteVenueDto>
        {
            new()
            {
                VenueId = venueId,
                VenueName = "Sân cầu lông",
                Address = "Q1",
                Rating = 5.0,
                MinPrice = 80000m,
                AddedAt = DateTime.UtcNow
            }
        };

        var favRepoMock = new Mock<IFavoriteVenueRepository>();
        favRepoMock.Setup(r => r.GetFavoriteVenuesAsync(userId)).ReturnsAsync(expectedList);
        favRepoMock.Setup(r => r.IsFavoriteAsync(userId, venueId)).ReturnsAsync(true);
        favRepoMock.Setup(r => r.IsFavoriteAsync(userId, It.Is<Guid>(id => id != venueId))).ReturnsAsync(false);

        var uowMock = new Mock<IUnitOfWork>();
        var service = new FavoriteVenueService(favRepoMock.Object, uowMock.Object);

        var list = (await service.GetFavoriteVenuesAsync(userId)).ToList();
        list.Should().ContainSingle();
        list[0].Rating.Should().Be(5.0);
        list[0].MinPrice.Should().Be(80000m);

        (await service.IsFavoriteAsync(userId, venueId)).Should().BeTrue();
        (await service.IsFavoriteAsync(userId, Guid.NewGuid())).Should().BeFalse();
        uowMock.Verify(u => u.Repository<FavoriteVenue>(), Times.Never);
    }
}
