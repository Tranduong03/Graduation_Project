using FluentAssertions;
using Moq;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Services.Bookings;

namespace SportConnect.UnitTests.Wave2;

public class BookingPaymentOrderHandlerTests
{
    [Fact]
    public async Task ValidateAndBuildRequestAsync_ThrowsNotFoundForbiddenAndBadRequest_OnInvalidBookingState()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var missingId = Guid.NewGuid();
        var pendingId = Guid.NewGuid();
        var confirmedId = Guid.NewGuid();

        var repoMock = new Mock<IGenericRepository<Booking>>();
        repoMock.Setup(r => r.GetByIdAsync(missingId)).ReturnsAsync((Booking?)null);
        repoMock.Setup(r => r.GetByIdAsync(pendingId)).ReturnsAsync(new Booking
        {
            Id = pendingId,
            BookerId = ownerId,
            Status = "PENDING",
            TotalPrice = 200000m
        });
        repoMock.Setup(r => r.GetByIdAsync(confirmedId)).ReturnsAsync(new Booking
        {
            Id = confirmedId,
            BookerId = ownerId,
            Status = "CONFIRMED",
            TotalPrice = 200000m
        });

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Booking>()).Returns(repoMock.Object);

        var handler = new BookingPaymentOrderHandler(uowMock.Object);

        var notFound = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.ValidateAndBuildRequestAsync(missingId, ownerId, "127.0.0.1"));
        notFound.ErrorCode.Should().Be(ErrorCodes.PaymentOrderNotFound);

        var forbidden = await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.ValidateAndBuildRequestAsync(pendingId, otherId, "127.0.0.1"));
        forbidden.ErrorCode.Should().Be(ErrorCodes.PaymentForbidden);

        var badRequest = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.ValidateAndBuildRequestAsync(confirmedId, ownerId, "127.0.0.1"));
        badRequest.ErrorCode.Should().Be(ErrorCodes.PaymentInvalidOrderStatus);
    }

    [Fact]
    public async Task ValidateAndBuildRequestAsync_ReturnsGenericPaymentRequest_ForPendingOwnedBooking()
    {
        var ownerId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();

        var repoMock = new Mock<IGenericRepository<Booking>>();
        repoMock.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(new Booking
        {
            Id = bookingId,
            BookerId = ownerId,
            Status = "PENDING",
            TotalPrice = 150000m
        });

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Booking>()).Returns(repoMock.Object);

        var handler = new BookingPaymentOrderHandler(uowMock.Object);

        var request = await handler.ValidateAndBuildRequestAsync(bookingId, ownerId, "192.168.1.10");

        handler.ServiceType.Should().Be("Booking");
        request.ReferenceId.Should().Be(bookingId);
        request.ServiceType.Should().Be("Booking");
        request.UserId.Should().Be(ownerId);
        request.Amount.Should().Be(150000m);
        request.OrderDescription.Should().Be($"Thanh toan dat san SportConnect booking: {bookingId}");
        request.IpAddress.Should().Be("192.168.1.10");
    }

    [Theory]
    [InlineData("PENDING", 100L, true, true, "04", "Invalid amount", "fail", "PENDING", 0)]
    [InlineData("CONFIRMED", 20000000L, true, true, "02", "Order already confirmed", "success", "CONFIRMED", 0)]
    [InlineData("CONFIRMED", 20000000L, false, true, "02", "Order already confirmed", "fail", "CONFIRMED", 0)]
    [InlineData("CANCELLED", 20000000L, true, true, "02", "Order status invalid", "fail", "CANCELLED", 0)]
    [InlineData("PENDING", 20000000L, false, true, "00", "Confirm Success", "fail", "PENDING", 0)]
    [InlineData("PENDING", 20000000L, true, false, "00", "Confirm Success", "pending", "PENDING", 0)]
    [InlineData("PENDING", 20000000L, true, true, "00", "Confirm Success", "success", "CONFIRMED", 1)]
    public async Task CompleteOrderAsync_HandlesAllStateTransitionsCorrectly(
        string initialStatus,
        long paidAmountTimes100,
        bool isSuccess,
        bool allowCommit,
        string expectedRspCode,
        string expectedMsg,
        string expectedRedirect,
        string expectedStatusAfter,
        int expectedSaveCalls)
    {
        var bookingId = Guid.NewGuid();
        var booking = new Booking
        {
            Id = bookingId,
            BookerId = Guid.NewGuid(),
            Status = initialStatus,
            TotalPrice = 200000m
        };

        var repoMock = new Mock<IGenericRepository<Booking>>();
        repoMock.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Booking>()).Returns(repoMock.Object);
        uowMock.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var handler = new BookingPaymentOrderHandler(uowMock.Object);

        var result = await handler.CompleteOrderAsync(bookingId, paidAmountTimes100, "TXN-123", isSuccess, allowCommit);

        result.RspCode.Should().Be(expectedRspCode);
        result.Message.Should().Be(expectedMsg);
        result.RedirectStatus.Should().Be(expectedRedirect);
        result.OrderId.Should().Be(bookingId.ToString());
        booking.Status.Should().Be(expectedStatusAfter);
        uowMock.Verify(u => u.CompleteAsync(), Times.Exactly(expectedSaveCalls));
        if (expectedSaveCalls > 0)
        {
            booking.ReceiptUrl.Should().Be("TXN-123");
            repoMock.Verify(r => r.Update(booking), Times.Once);
        }
    }

    [Fact]
    public async Task CanHandleAsync_And_CompleteOrderAsync_HandleExistingAndMissingBookings()
    {
        var existingId = Guid.NewGuid();
        var missingId = Guid.NewGuid();

        var repoMock = new Mock<IGenericRepository<Booking>>();
        repoMock.Setup(r => r.GetByIdAsync(existingId)).ReturnsAsync(new Booking { Id = existingId, TotalPrice = 100000m });
        repoMock.Setup(r => r.GetByIdAsync(missingId)).ReturnsAsync((Booking?)null);

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.Repository<Booking>()).Returns(repoMock.Object);

        var handler = new BookingPaymentOrderHandler(uowMock.Object);

        (await handler.CanHandleAsync(existingId)).Should().BeTrue();
        (await handler.CanHandleAsync(missingId)).Should().BeFalse();

        var missingResult = await handler.CompleteOrderAsync(missingId, 10000000L, "TXN-000", isSuccess: true, allowCommit: true);
        missingResult.RspCode.Should().Be("01");
        missingResult.Message.Should().Be("Order not found");
        missingResult.RedirectStatus.Should().Be("fail");
    }
}
