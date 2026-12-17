using FluentAssertions;
using Moq;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.UnitTests.Helpers;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Characterization;

public class NotificationAndFavoriteTests
{
    [Fact]
    public async Task NotificationService_CreatePersistsAndPublishesViaINotificationPublisher()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var userId = Guid.NewGuid();
        var publisher = new Mock<INotificationPublisher>();
        var service = new NotificationService(uow, publisher.Object);

        await service.CreateNotificationAsync(userId, "Thông báo mới", "Nội dung chi tiết");

        (await service.GetUnreadCountAsync(userId)).Should().Be(1);
        var list = (await service.GetUserNotificationsAsync(userId)).ToList();
        list.Should().HaveCount(1);
        publisher.Verify(p => p.SendNotificationToUserAsync(userId, "Thông báo mới"), Times.Once);

        await service.MarkAsReadAsync(list[0].Id, userId);
        (await service.GetUnreadCountAsync(userId)).Should().Be(0);
    }

    [Fact]
    public async Task FavoriteVenueService_ToggleAndGetFavoritesWithMinPriceAndEmptyPriceFallback()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        using var uow = new UnitOfWork(db);
        var userId = Guid.NewGuid();
        var venueWithRulesId = Guid.NewGuid();
        var venueNoRulesId = Guid.NewGuid();

        db.Venues.AddRange(
            new Venue { Id = venueWithRulesId, OwnerId = Guid.NewGuid(), Name = "Sân A", Address = "Q1" },
            new Venue { Id = venueNoRulesId, OwnerId = Guid.NewGuid(), Name = "Sân B", Address = "Q3" });
        db.PriceRules.AddRange(
            new PriceRule { VenueId = venueWithRulesId, Price = 120000m },
            new PriceRule { VenueId = venueWithRulesId, Price = 75000m });
        await db.SaveChangesAsync();

        var repo = new FavoriteVenueRepository(db);
        var service = new FavoriteVenueService(repo, uow);

        (await service.GetFavoriteVenuesAsync(userId)).Should().BeEmpty();
        (await repo.GetByUserAndVenueAsync(userId, venueWithRulesId)).Should().BeNull();
        (await service.IsFavoriteAsync(userId, venueWithRulesId)).Should().BeFalse();

        (await service.ToggleFavoriteAsync(userId, venueWithRulesId)).Should().BeTrue();
        await Task.Delay(15);
        (await service.ToggleFavoriteAsync(userId, venueNoRulesId)).Should().BeTrue();
        (await service.IsFavoriteAsync(userId, venueWithRulesId)).Should().BeTrue();

        var favorites = (await service.GetFavoriteVenuesAsync(userId)).ToList();
        favorites.Should().HaveCount(2);
        // Descending order by CreatedAt
        favorites[0].VenueId.Should().Be(venueNoRulesId);
        favorites[0].MinPrice.Should().Be(0m);
        favorites[0].Rating.Should().Be(5.0);
        favorites[0].ImageUrl.Should().BeNull();

        favorites[1].VenueId.Should().Be(venueWithRulesId);
        favorites[1].MinPrice.Should().Be(75000m);

        (await service.ToggleFavoriteAsync(userId, venueWithRulesId)).Should().BeFalse();
        (await service.IsFavoriteAsync(userId, venueWithRulesId)).Should().BeFalse();
    }
}
