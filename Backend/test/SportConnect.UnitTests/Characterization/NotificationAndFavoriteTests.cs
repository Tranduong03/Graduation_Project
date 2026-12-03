using FluentAssertions;
using Moq;
using SportConnect.Application.Interfaces;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.Characterization;

public class NotificationAndFavoriteTests
{
    [Fact]
    public async Task NotificationService_CreatePersistsAndPublishesViaINotificationPublisher()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var publisher = new Mock<INotificationPublisher>();
        var service = new NotificationService(db, publisher.Object);

        await service.CreateNotificationAsync(userId, "Thông báo mới", "Nội dung chi tiết");

        (await service.GetUnreadCountAsync(userId)).Should().Be(1);
        var list = (await service.GetUserNotificationsAsync(userId)).ToList();
        list.Should().HaveCount(1);
        publisher.Verify(p => p.SendNotificationToUserAsync(userId, "Thông báo mới"), Times.Once);

        await service.MarkAsReadAsync(list[0].Id, userId);
        (await service.GetUnreadCountAsync(userId)).Should().Be(0);
    }

    [Fact]
    public async Task FavoriteVenueService_ToggleAndGetFavoritesWithMinPrice()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        db.Venues.Add(new Venue { Id = venueId, OwnerId = Guid.NewGuid(), Name = "Sân A", Address = "Q1" });
        db.PriceRules.AddRange(
            new PriceRule { VenueId = venueId, Price = 120000m },
            new PriceRule { VenueId = venueId, Price = 75000m }
        );
        await db.SaveChangesAsync();

        var service = new FavoriteVenueService(db);

        (await service.ToggleFavoriteAsync(userId, venueId)).Should().BeTrue();
        (await service.IsFavoriteAsync(userId, venueId)).Should().BeTrue();

        var favorites = (await service.GetFavoriteVenuesAsync(userId)).ToList();
        favorites.Should().HaveCount(1);
        favorites[0].MinPrice.Should().Be(75000m);

        (await service.ToggleFavoriteAsync(userId, venueId)).Should().BeFalse();
        (await service.IsFavoriteAsync(userId, venueId)).Should().BeFalse();
    }
}
