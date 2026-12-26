using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SportConnect.API.Services;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Options;
using SportConnect.Application.Services.Bookings;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.Wave4;

public class SlotHoldAndExpirationTests
{
    private static (Guid venueId, Guid courtId) SeedVenueAndCourt(Infrastructure.Persistence.Context.MyDbContext db)
    {
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        db.Venues.Add(new Venue
        {
            Id = venueId,
            OwnerId = ownerId,
            Name = "Sân Cầu Lông Test",
            Address = "123 Lê Lợi, Q1",
            BankQrUrl = "https://img.test/qr.png",
            BankName = "BIDV",
            BankAccountNumber = "8877755362",
            BankAccountName = "HO KINH DOANH TEST",
            OperatingStartHour = TimeSpan.FromHours(6),
            OperatingEndHour = TimeSpan.FromHours(22),
            Status = "ACTIVE"
        });

        db.Courts.Add(new Court
        {
            Id = courtId,
            VenueId = venueId,
            CourtName = "Sân 1",
            SportType = "Cầu lông",
            Status = "AVAILABLE"
        });

        db.PriceRules.Add(new PriceRule
        {
            VenueId = venueId,
            StartHour = TimeSpan.FromHours(6),
            EndHour = TimeSpan.FromHours(22),
            Price = 100_000m,
            SportType = "Cầu lông"
        });

        db.SaveChanges();
        return (venueId, courtId);
    }

    [Fact]
    public async Task HoldSlotsAsync_ConcurrentUsers_OnlyFirstSucceedsAndPublishesRealtimeEvent()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext($"SlotHold_{Guid.NewGuid()}");
        var (venueId, courtId) = SeedVenueAndCourt(db);
        var uow = new UnitOfWork(db);
        var store = new InMemorySlotHoldStore();
        var publisherMock = new Mock<IBookingRealtimePublisher>();
        var options = Options.Create(new BookingHoldSettings { HoldDurationSeconds = 180 });
        var service = new SlotHoldService(uow, store, publisherMock.Object, options);

        var start = VietnamTime.Now.Date.AddDays(1).AddHours(10);
        var end = start.AddHours(1);
        var dto = new CreateSlotHoldDto
        {
            VenueId = venueId,
            Slots = new List<SlotRangeDto> { new() { CourtId = courtId, StartTime = start, EndTime = end } }
        };

        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        var holdResult = await service.HoldSlotsAsync(userA, dto);
        holdResult.HoldDurationSeconds.Should().Be(180);
        holdResult.HoldExpiresAt.Should().BeAfter(DateTime.UtcNow.AddSeconds(170));

        // User B cố giữ cùng khung giờ -> phải bị từ chối với BookingSlotHeldByOther
        var act = () => service.HoldSlotsAsync(userB, dto);
        var ex = await act.Should().ThrowAsync<BadRequestException>();
        ex.Which.ErrorCode.Should().Be(ErrorCodes.BookingSlotHeldByOther);

        publisherMock.Verify(
            p => p.PublishSlotEventsAsync(
                It.Is<IEnumerable<SlotAvailabilityEventDto>>(evts =>
                    evts.Any(e => e.EventType == "HELD" && e.CourtId == courtId && e.UserId == userA)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task InMemorySlotHoldStore_PurgeExpired_ReleasesAfter180Seconds()
    {
        var clock = new DateTime(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
        var store = new InMemorySlotHoldStore(() => clock);

        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var slot = new SlotRangeDto
        {
            CourtId = courtId,
            StartTime = new DateTime(2026, 12, 25, 16, 0, 0),
            EndTime = new DateTime(2026, 12, 25, 17, 0, 0)
        };

        var first = await store.TryAcquireAsync(venueId, userA, new[] { slot }, TimeSpan.FromSeconds(180));
        first.Succeeded.Should().BeTrue();
        store.IsHeldByAnotherUser(courtId, slot.StartTime, slot.EndTime, userB).Should().BeTrue();

        // Sau 181 giây -> hết hạn
        clock = clock.AddSeconds(181);
        store.IsHeldByAnotherUser(courtId, slot.StartTime, slot.EndTime, userB).Should().BeFalse();

        var second = await store.TryAcquireAsync(venueId, userB, new[] { slot }, TimeSpan.FromSeconds(180));
        second.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task CreateBookingAsync_BlocksOtherUserWhenHeld_AndAllowsHolderToConfirmPaymentWithin180s()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext($"SlotHold_{Guid.NewGuid()}");
        var (venueId, courtId) = SeedVenueAndCourt(db);
        var uow = new UnitOfWork(db);
        var store = new InMemorySlotHoldStore();
        var publisherMock = new Mock<IBookingRealtimePublisher>();
        var options = Options.Create(new BookingHoldSettings { HoldDurationSeconds = 180 });

        var holdService = new SlotHoldService(uow, store, publisherMock.Object, options);
        var bookingService = new BookingService(uow, new PricingRuleSelector(), store, publisherMock.Object, options);

        var start = VietnamTime.Now.Date.AddDays(1).AddHours(14);
        var end = start.AddHours(1);
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        await holdService.HoldSlotsAsync(userA, new CreateSlotHoldDto
        {
            VenueId = venueId,
            Slots = new List<SlotRangeDto> { new() { CourtId = courtId, StartTime = start, EndTime = end } }
        });

        // User B gọi CreateBookingAsync -> bị chặn bởi soft-hold của User A
        var actB = () => bookingService.CreateBookingAsync(userB, new CreateBookingDto
        {
            CourtId = courtId,
            StartTime = start,
            EndTime = end
        });
        var exB = await actB.Should().ThrowAsync<BadRequestException>();
        exB.Which.ErrorCode.Should().Be(ErrorCodes.BookingSlotHeldByOther);

        // User A tạo booking thành công -> Status = HOLDING, có đủ thông tin ngân hàng sân
        var created = await bookingService.CreateBookingAsync(userA, new CreateBookingDto
        {
            CourtId = courtId,
            StartTime = start,
            EndTime = end
        });
        created.Status.Should().Be("HOLDING");
        created.HoldExpiresAt.Should().NotBeNull();
        created.VenueBankName.Should().Be("BIDV");
        created.VenueBankAccountNumber.Should().Be("8877755362");

        // User A xác nhận chuyển khoản kèm ảnh bill trong 180s -> PENDING + broadcast BOOKED
        var confirmed = await bookingService.ConfirmBookingPaymentAsync(
            created.Id,
            userA,
            new ConfirmBookingPaymentDto { ReceiptUrl = "https://cdn.test/receipt-a.jpg" });
        confirmed.Status.Should().Be("PENDING");
        confirmed.HoldExpiresAt.Should().BeNull();

        publisherMock.Verify(
            p => p.PublishSlotEventsAsync(
                It.Is<IEnumerable<SlotAvailabilityEventDto>>(evts =>
                    evts.Any(e => e.EventType == "BOOKED" && e.CourtId == courtId)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task BookingHoldExpirationWorker_CancelsExpiredHoldingBookings_RefundsVoucher_AndPublishesCancelled()
    {
        var dbName = $"SlotHold_{Guid.NewGuid()}";
        Guid venueId;
        Guid courtId;
        Guid voucherId;
        Guid expiredBookingId;

        using (var seedDb = TestDbContextFactory.CreateInMemoryContext(dbName))
        {
            (venueId, courtId) = SeedVenueAndCourt(seedDb);

            var voucher = new Voucher
            {
                VenueId = venueId,
                Code = "SALE10",
                DiscountPercent = 10,
                MaxUse = 10,
                UsedCount = 1,
                ExpiryDate = VietnamTime.Now.AddDays(5),
                Status = "ACTIVE"
            };
            seedDb.Vouchers.Add(voucher);
            voucherId = voucher.Id;

            var expiredBooking = new Booking
            {
                BookerId = Guid.NewGuid(),
                CourtId = courtId,
                StartTime = VietnamTime.Now.Date.AddDays(1).AddHours(18),
                EndTime = VietnamTime.Now.Date.AddDays(1).AddHours(19),
                TotalPrice = 90_000m,
                DiscountAmount = 10_000m,
                VoucherId = voucher.Id,
                Status = "HOLDING",
                HoldExpiresAt = DateTime.UtcNow.AddSeconds(-5),
                CreatedAt = DateTime.UtcNow.AddSeconds(-185)
            };
            seedDb.Bookings.Add(expiredBooking);
            seedDb.SaveChanges();
            expiredBookingId = expiredBooking.Id;
        }

        var services = new ServiceCollection();
        services.AddScoped<IUnitOfWork>(_ => new UnitOfWork(TestDbContextFactory.CreateInMemoryContext(dbName)));
        using var sp = services.BuildServiceProvider();

        var store = new InMemorySlotHoldStore();
        var publisherMock = new Mock<IBookingRealtimePublisher>();
        var worker = new BookingHoldExpirationWorker(
            sp.GetRequiredService<IServiceScopeFactory>(),
            store,
            publisherMock.Object,
            Options.Create(new BookingHoldSettings { HoldDurationSeconds = 180, CleanupIntervalSeconds = 10 }),
            NullLogger<BookingHoldExpirationWorker>.Instance);

        await worker.ProcessExpiredHoldsAsync();

        using var verifyDb = TestDbContextFactory.CreateInMemoryContext(dbName);
        var refreshedBooking = verifyDb.Bookings.Single(b => b.Id == expiredBookingId);
        refreshedBooking.Status.Should().Be("CANCELLED");

        var refreshedVoucher = verifyDb.Vouchers.Single(v => v.Id == voucherId);
        refreshedVoucher.UsedCount.Should().Be(0);

        publisherMock.Verify(
            p => p.PublishSlotEventsAsync(
                It.Is<IEnumerable<SlotAvailabilityEventDto>>(evts =>
                    evts.Any(e => e.EventType == "CANCELLED" && e.CourtId == courtId)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
