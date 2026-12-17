using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Services.Users;

namespace SportConnect.UnitTests.Wave2;

public class NotificationServiceTests
{
    [Fact]
    public async Task CreateNotificationAsync_PersistsViaUnitOfWork_AndPublishesRealtimeWithoutDbContext()
    {
        var userId = Guid.NewGuid();
        Notification? added = null;

        var repoMock = new Mock<IGenericRepository<Notification>>();
        repoMock.Setup(r => r.AddAsync(It.IsAny<Notification>()))
            .Callback<Notification>(n => added = n)
            .Returns(Task.CompletedTask);

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Notification>()).Returns(repoMock.Object);
        uowMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var publisherMock = new Mock<INotificationPublisher>();

        var service = new NotificationService(uowMock.Object, publisherMock.Object);
        await service.CreateNotificationAsync(userId, "Kèo mới", "Có người xin vào kèo");

        added.Should().NotBeNull();
        added!.UserId.Should().Be(userId);
        added.Title.Should().Be("Kèo mới");
        added.Message.Should().Be("Có người xin vào kèo");
        added.IsRead.Should().BeFalse();

        uowMock.Verify(u => u.CompleteAsync(), Times.Once);
        publisherMock.Verify(p => p.SendNotificationToUserAsync(userId, "Kèo mới"), Times.Once);
    }

    [Fact]
    public async Task CreateNotificationAsync_DoesNotPublish_WhenSaveFailsOrInputsNull()
    {
        var userId = Guid.NewGuid();
        var repoMock = new Mock<IGenericRepository<Notification>>();
        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Notification>()).Returns(repoMock.Object);
        uowMock.Setup(u => u.CompleteAsync()).ThrowsAsync(new InvalidOperationException("DB down"));
        var publisherMock = new Mock<INotificationPublisher>();

        var service = new NotificationService(uowMock.Object, publisherMock.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateNotificationAsync(userId, "Title", "Body"));
        publisherMock.Verify(p => p.SendNotificationToUserAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateNotificationAsync(userId, null!, "Body"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateNotificationAsync(userId, "Title", null!));
    }

    [Fact]
    public async Task GetUserNotificationsAsync_And_UnreadCount_UseSqlCountAndOrderCorrectly()
    {
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var older = new Notification { UserId = userId, Title = "Old", Message = "M1", IsRead = true, CreatedAt = DateTime.UtcNow.AddHours(-2) };
        var newer = new Notification { UserId = userId, Title = "New", Message = "M2", IsRead = false, CreatedAt = DateTime.UtcNow };
        var foreign = new Notification { UserId = otherUserId, Title = "Other", Message = "M3", IsRead = false, CreatedAt = DateTime.UtcNow };

        var all = new[] { older, newer, foreign };

        var repoMock = new Mock<IGenericRepository<Notification>>();
        repoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Notification, bool>>>()))
            .ReturnsAsync((Expression<Func<Notification, bool>> pred) => all.Where(pred.Compile()).ToList());
        repoMock.Setup(r => r.CountAsync(It.IsAny<Expression<Func<Notification, bool>>>()))
            .ReturnsAsync((Expression<Func<Notification, bool>> pred) => all.Count(pred.Compile()));

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Notification>()).Returns(repoMock.Object);

        var service = new NotificationService(uowMock.Object, Mock.Of<INotificationPublisher>());

        var items = (await service.GetUserNotificationsAsync(userId)).ToList();
        items.Should().HaveCount(2);
        items[0].Title.Should().Be("New");
        items[1].Title.Should().Be("Old");

        (await service.GetUnreadCountAsync(userId)).Should().Be(1);
        (await service.GetUserNotificationsAsync(Guid.NewGuid())).Should().BeEmpty();
        (await service.GetUnreadCountAsync(Guid.NewGuid())).Should().Be(0);
        repoMock.Verify(r => r.CountAsync(It.IsAny<Expression<Func<Notification, bool>>>()), Times.Exactly(2));
    }

    [Fact]
    public async Task MarkAsReadAsync_And_MarkAllAsReadAsync_HandleMissingAlreadyReadAndForeignNoOps()
    {
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var ownUnread = new Notification { Id = Guid.NewGuid(), UserId = userId, IsRead = false };
        var ownAlreadyRead = new Notification { Id = Guid.NewGuid(), UserId = userId, IsRead = true };
        var ownUnread2 = new Notification { Id = Guid.NewGuid(), UserId = userId, IsRead = false };
        var foreignUnread = new Notification { Id = Guid.NewGuid(), UserId = otherUserId, IsRead = false };

        var store = new List<Notification> { ownUnread, ownAlreadyRead, ownUnread2, foreignUnread };

        var repoMock = new Mock<IGenericRepository<Notification>>();
        repoMock.Setup(r => r.GetByIdAsync(ownUnread.Id)).ReturnsAsync(ownUnread);
        repoMock.Setup(r => r.GetByIdAsync(ownAlreadyRead.Id)).ReturnsAsync(ownAlreadyRead);
        repoMock.Setup(r => r.GetByIdAsync(foreignUnread.Id)).ReturnsAsync(foreignUnread);
        repoMock.Setup(r => r.GetByIdAsync(It.Is<Guid>(id => id != ownUnread.Id && id != ownAlreadyRead.Id && id != foreignUnread.Id)))
            .ReturnsAsync((Notification?)null);
        repoMock.Setup(r => r.FindAsync(It.IsAny<Expression<Func<Notification, bool>>>()))
            .ReturnsAsync((Expression<Func<Notification, bool>> pred) => store.Where(pred.Compile()).ToList());

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Notification>()).Returns(repoMock.Object);
        uowMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var service = new NotificationService(uowMock.Object, Mock.Of<INotificationPublisher>());

        // Missing, foreign, and already-read -> no SaveChanges
        await service.MarkAsReadAsync(Guid.NewGuid(), userId);
        await service.MarkAsReadAsync(foreignUnread.Id, userId);
        await service.MarkAsReadAsync(ownAlreadyRead.Id, userId);
        foreignUnread.IsRead.Should().BeFalse();
        uowMock.Verify(u => u.CompleteAsync(), Times.Never);

        // Own unread -> updates & saves
        await service.MarkAsReadAsync(ownUnread.Id, userId);
        ownUnread.IsRead.Should().BeTrue();
        uowMock.Verify(u => u.CompleteAsync(), Times.Once);

        // MarkAllAsRead updates remaining unread own notifications
        await service.MarkAllAsReadAsync(userId);
        ownUnread2.IsRead.Should().BeTrue();
        uowMock.Verify(u => u.CompleteAsync(), Times.Exactly(2));

        // Second MarkAllAsRead with 0 unread -> no SaveChanges
        await service.MarkAllAsReadAsync(userId);
        uowMock.Verify(u => u.CompleteAsync(), Times.Exactly(2));
    }
}
