using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Options;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Owner;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.V1Wave2;

public class Wave2BookingAndCourtBlockTests
{
    private static (User owner, User player, Venue venue, Court court) SeedBasicEntities(
        SportConnect.Infrastructure.Persistence.Context.MyDbContext db,
        bool allowOnlineBooking = true)
    {
        var owner = new User { Username = $"owner_{Guid.NewGuid():N}"[..16], Email = $"{Guid.NewGuid():N}@o.com", FullName = "Chủ Sân A" };
        var player = new User { Username = $"player_{Guid.NewGuid():N}"[..16], Email = $"{Guid.NewGuid():N}@p.com", FullName = "Người Chơi B", Phone = "0909111222" };
        var venue = new Venue
        {
            OwnerId = owner.Id,
            Name = "CLB Cầu Lông Thủ Đức",
            Address = "123 Võ Văn Ngân",
            ContactPhone = "0909000111",
            ZaloContact = "0909000111",
            AllowOnlineBooking = allowOnlineBooking,
            OperatingStartHour = new TimeSpan(6, 0, 0),
            OperatingEndHour = new TimeSpan(22, 0, 0),
            Status = VenueStatuses.Active
        };
        var court = new Court
        {
            VenueId = venue.Id,
            CourtName = "Sân 1",
            SportType = "Cầu lông",
            Status = "AVAILABLE"
        };
        db.Users.AddRange(owner, player);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.PriceRules.Add(new PriceRule
        {
            VenueId = venue.Id,
            DayOfWeek = null,
            StartHour = new TimeSpan(6, 0, 0),
            EndHour = new TimeSpan(22, 0, 0),
            Price = 100000m,
            SportType = "Cầu lông"
        });
        db.SaveChanges();
        return (owner, player, venue, court);
    }

    [Fact]
    public async Task ConfirmBookingPaymentAsync_RequiresReceiptUrl_AndNotifiesOwnerWhenUploaded()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, player, _, court) = SeedBasicEntities(db);
        var start = VietnamTime.Now.Date.AddDays(1).AddHours(18);
        var end = start.AddHours(1);

        var holding = new Booking
        {
            BookerId = player.Id,
            CourtId = court.Id,
            StartTime = start,
            EndTime = end,
            TotalPrice = 100000m,
            Status = "HOLDING",
            HoldExpiresAt = DateTime.UtcNow.AddMinutes(3)
        };
        db.Bookings.Add(holding);
        await db.SaveChangesAsync();

        var notifyMock = new Mock<INotificationService>();
        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow, new PricingRuleSelector(), notificationService: notifyMock.Object);

        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.ConfirmBookingPaymentAsync(holding.Id, player.Id, new ConfirmBookingPaymentDto { ReceiptUrl = "  " }));
        ex.ErrorCode.Should().Be(ErrorCodes.BookingReceiptRequired);

        var confirmed = await service.ConfirmBookingPaymentAsync(holding.Id, player.Id, new ConfirmBookingPaymentDto
        {
            ReceiptUrl = "https://res.cloudinary.com/demo/bill.jpg"
        });
        confirmed.Status.Should().Be("PENDING");
        confirmed.ReceiptUrl.Should().Be("https://res.cloudinary.com/demo/bill.jpg");
        confirmed.HoldExpiresAt.Should().BeNull();

        notifyMock.Verify(n => n.CreateNotificationAsync(owner.Id, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task CancelBookingAsync_AllowsHoldingOnly_BlocksPendingAndConfirmed()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, player, _, court) = SeedBasicEntities(db);
        var baseStart = VietnamTime.Now.Date.AddDays(2).AddHours(8);

        var holding = new Booking { BookerId = player.Id, CourtId = court.Id, StartTime = baseStart, EndTime = baseStart.AddHours(1), TotalPrice = 100000m, Status = "HOLDING", HoldExpiresAt = DateTime.UtcNow.AddMinutes(3) };
        var pending = new Booking { BookerId = player.Id, CourtId = court.Id, StartTime = baseStart.AddHours(2), EndTime = baseStart.AddHours(3), TotalPrice = 100000m, Status = "PENDING", ReceiptUrl = "https://cdn/bill.jpg" };
        var ownerCreated = new Booking { BookerId = player.Id, CreatedByOwnerId = owner.Id, CourtId = court.Id, StartTime = baseStart.AddHours(4), EndTime = baseStart.AddHours(5), TotalPrice = 100000m, Status = "HOLDING" };
        db.Bookings.AddRange(holding, pending, ownerCreated);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow, new PricingRuleSelector());

        (await service.CancelBookingAsync(holding.Id, player.Id)).Should().BeTrue();
        db.Bookings.Single(b => b.Id == holding.Id).Status.Should().Be("CANCELLED");

        var pendingEx = await Assert.ThrowsAsync<BadRequestException>(() => service.CancelBookingAsync(pending.Id, player.Id));
        pendingEx.ErrorCode.Should().Be(ErrorCodes.BookingContactOwnerToCancel);

        var ownerCreatedEx = await Assert.ThrowsAsync<BadRequestException>(() => service.CancelBookingAsync(ownerCreated.Id, player.Id));
        ownerCreatedEx.ErrorCode.Should().Be(ErrorCodes.BookingContactOwnerToCancel);
    }

    [Fact]
    public async Task OwnerBookingService_CancelRequiresReason_SavesReason_RefundsVoucher_AndNotifiesBooker()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, player, venue, court) = SeedBasicEntities(db);
        var voucher = new Voucher { VenueId = venue.Id, Code = "GIAM10", DiscountPercent = 10, MaxUse = 5, UsedCount = 1, ExpiryDate = DateTime.UtcNow.AddDays(5), Status = "ACTIVE" };
        db.Vouchers.Add(voucher);

        var booking = new Booking
        {
            BookerId = player.Id,
            CourtId = court.Id,
            StartTime = VietnamTime.Now.Date.AddDays(1).AddHours(19),
            EndTime = VietnamTime.Now.Date.AddDays(1).AddHours(20),
            TotalPrice = 90000m,
            DiscountAmount = 10000m,
            VoucherId = voucher.Id,
            Status = "PENDING",
            ReceiptUrl = "https://cdn/bill.jpg"
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IBookingRealtimePublisher>();
        var notifyMock = new Mock<INotificationService>();
        using var uow = new UnitOfWork(db);
        var service = new OwnerBookingService(uow, new PricingRuleSelector(), publisherMock.Object, notifyMock.Object);

        var reasonEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateBookingStatusAsync(booking.Id, owner.Id, "CANCELLED", "  "));
        reasonEx.ErrorCode.Should().Be(ErrorCodes.BookingCancelReasonRequired);

        var ok = await service.UpdateBookingStatusAsync(booking.Id, owner.Id, "CANCELLED", "Ảnh chuyển khoản không hợp lệ");
        ok.Should().BeTrue();

        var saved = db.Bookings.Single(b => b.Id == booking.Id);
        saved.Status.Should().Be("CANCELLED");
        saved.CancelReason.Should().Be("Ảnh chuyển khoản không hợp lệ");
        saved.CancelledByUserId.Should().Be(owner.Id);
        saved.CancelledAt.Should().NotBeNull();
        db.Vouchers.Single(v => v.Id == voucher.Id).UsedCount.Should().Be(0);

        publisherMock.Verify(p => p.PublishSlotEventsAsync(
            It.Is<IEnumerable<SlotAvailabilityEventDto>>(e => e.Any(x => x.EventType == "CANCELLED" && x.CourtId == court.Id)),
            It.IsAny<CancellationToken>()), Times.Once);
        notifyMock.Verify(n => n.CreateNotificationAsync(
            player.Id,
            It.IsAny<string>(),
            It.Is<string>(m => m.Contains("Ảnh chuyển khoản không hợp lệ"))), Times.Once);
    }

    [Fact]
    public async Task VenueOnlineBookingDisabled_StillShowsAvailability_ButBlocksHoldAndCreateBooking()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (_, player, venue, court) = SeedBasicEntities(db, allowOnlineBooking: false);
        var start = VietnamTime.Now.Date.AddDays(1).AddHours(17);
        var end = start.AddHours(1);

        using var uow = new UnitOfWork(db);
        var bookingService = new BookingService(uow, new PricingRuleSelector());
        var availability = await bookingService.GetAvailabilityAsync(venue.Id, start.Date, player.Id);
        availability.Should().ContainSingle();
        availability[0].TimeSlots.Should().NotBeEmpty();

        var createEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            bookingService.CreateBookingAsync(player.Id, new CreateBookingDto { CourtId = court.Id, StartTime = start, EndTime = end }));
        createEx.ErrorCode.Should().Be(ErrorCodes.BookingOnlineDisabled);

        var holdService = new SlotHoldService(
            uow,
            new InMemorySlotHoldStore(),
            new Mock<IBookingRealtimePublisher>().Object,
            Options.Create(new BookingHoldSettings()));

        var holdEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            holdService.HoldSlotsAsync(player.Id, new CreateSlotHoldDto
            {
                VenueId = venue.Id,
                Slots = [new SlotRangeDto { CourtId = court.Id, StartTime = start, EndTime = end }]
            }));
        holdEx.ErrorCode.Should().Be(ErrorCodes.BookingOnlineDisabled);
    }

    [Fact]
    public async Task CourtBlockService_CreatesBlocks_RejectsOverlapWithBooking_AndBlocksAvailability()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, player, venue, court) = SeedBasicEntities(db);
        var targetDate = VietnamTime.Now.Date.AddDays(2);
        var existingBooking = new Booking
        {
            BookerId = player.Id,
            CourtId = court.Id,
            StartTime = targetDate.AddHours(18),
            EndTime = targetDate.AddHours(19),
            TotalPrice = 100000m,
            Status = "CONFIRMED"
        };
        db.Bookings.Add(existingBooking);
        await db.SaveChangesAsync();

        var publisherMock = new Mock<IBookingRealtimePublisher>();
        using var uow = new UnitOfWork(db);
        ICourtBlockService blockService = new CourtBlockService(uow, publisherMock.Object);

        // Overlapping existing booking -> rejected
        var conflictEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            blockService.CreateBlockAsync(venue.Id, owner.Id, new CreateCourtBlockDto
            {
                CourtId = court.Id,
                StartTime = targetDate.AddHours(17).AddMinutes(30),
                EndTime = targetDate.AddHours(18).AddMinutes(30),
                BlockType = "MAINTENANCE",
                Reason = "Sửa đèn"
            }));
        conflictEx.ErrorCode.Should().Be(ErrorCodes.CourtBlockConflictWithBooking);

        // Non-overlapping block -> created & reflected in availability and blocks booking
        var block = await blockService.CreateBlockAsync(venue.Id, owner.Id, new CreateCourtBlockDto
        {
            CourtId = null, // whole venue
            StartTime = targetDate.AddHours(10),
            EndTime = targetDate.AddHours(12),
            BlockType = "EVENT",
            Reason = "Giải nội bộ"
        });
        block.Id.Should().NotBeEmpty();

        var bookingService = new BookingService(uow, new PricingRuleSelector());
        var availability = await bookingService.GetAvailabilityAsync(venue.Id, targetDate, player.Id);
        var blockedSlot = availability[0].TimeSlots.Single(s => s.StartTime == targetDate.AddHours(10));
        blockedSlot.SlotStatus.Should().Be("BLOCKED");
        blockedSlot.IsAvailable.Should().BeFalse();

        var bookBlockedEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            bookingService.CreateBookingAsync(player.Id, new CreateBookingDto
            {
                CourtId = court.Id,
                StartTime = targetDate.AddHours(10),
                EndTime = targetDate.AddHours(11)
            }));
        bookBlockedEx.ErrorCode.Should().Be(ErrorCodes.BookingSlotBlocked);

        // Delete block -> slot available again
        await blockService.DeleteBlockAsync(venue.Id, block.Id, owner.Id);
        var afterDelete = await bookingService.GetAvailabilityAsync(venue.Id, targetDate, player.Id);
        afterDelete[0].TimeSlots.Single(s => s.StartTime == targetDate.AddHours(10)).SlotStatus.Should().Be("AVAILABLE");
    }

    [Fact]
    public async Task BookingService_GetBookingInvoiceAsync_IncludesCourtAndActivePosOrders()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, player, venue, court) = SeedBasicEntities(db);
        var booking = new Booking
        {
            BookerId = player.Id,
            CourtId = court.Id,
            CustomerName = "Khách Bill Riêng",
            CustomerPhone = "0909111222",
            StartTime = VietnamTime.Now.Date.AddDays(1).AddHours(19),
            EndTime = VietnamTime.Now.Date.AddDays(1).AddHours(21),
            TotalPrice = 180000m,
            DiscountAmount = 20000m,
            Status = "CONFIRMED",
            ReceiptUrl = "https://cdn/bill.jpg"
        };
        var product = new VenueProduct { VenueId = venue.Id, Name = "Nước Revive", SellPrice = 15000m, CostPrice = 8000m, Stock = 20 };
        var paidPos = new PosOrder
        {
            VenueId = venue.Id,
            CourtId = court.Id,
            BookingId = booking.Id,
            TotalAmount = 30000m,
            TotalCost = 16000m,
            Status = "PAID",
            Items = [new PosOrderItem { ProductId = product.Id, ProductNameSnapshot = "Nước Revive", Quantity = 2, UnitPrice = 15000m, UnitCost = 8000m }]
        };
        var cancelledPos = new PosOrder
        {
            VenueId = venue.Id,
            CourtId = court.Id,
            BookingId = booking.Id,
            TotalAmount = 15000m,
            TotalCost = 8000m,
            Status = "CANCELLED",
            Items = [new PosOrderItem { ProductId = product.Id, ProductNameSnapshot = "Nước Revive", Quantity = 1, UnitPrice = 15000m, UnitCost = 8000m }]
        };
        db.Bookings.Add(booking);
        db.VenueProducts.Add(product);
        db.PosOrders.AddRange(paidPos, cancelledPos);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var service = new BookingService(uow, new PricingRuleSelector());
        var invoice = await service.GetBookingInvoiceAsync(booking.Id, owner.Id, isAdmin: false);

        invoice.BookingId.Should().Be(booking.Id);
        invoice.CustomerName.Should().Be("Khách Bill Riêng");
        invoice.SportType.Should().Be("Cầu lông");
        invoice.HasMatch.Should().BeFalse();
        invoice.MatchId.Should().BeNull();
        invoice.BasePrice.Should().Be(200000m);
        invoice.DiscountAmount.Should().Be(20000m);
        invoice.CourtAmount.Should().Be(180000m);
        invoice.PosItems.Should().ContainSingle();
        invoice.PosAmount.Should().Be(30000m);
        invoice.GrandTotal.Should().Be(210000m);
    }
}
