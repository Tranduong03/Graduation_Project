using SportConnect.Application.DTOs.Payment;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Bookings;

public class BookingPaymentOrderHandler : IPaymentOrderHandler
{
    private readonly IUnitOfWork _unitOfWork;

    public BookingPaymentOrderHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public string ServiceType => "Booking";

    public async Task<bool> CanHandleAsync(Guid referenceId)
    {
        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(referenceId);
        return booking != null;
    }

    public async Task<PaymentRequest> ValidateAndBuildRequestAsync(Guid referenceId, Guid userId, string ipAddress)
    {
        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(referenceId);
        if (booking == null)
        {
            throw new NotFoundException("Không tìm thấy đơn đặt sân.", ErrorCodes.PaymentOrderNotFound);
        }

        if (booking.BookerId != userId)
        {
            throw new ForbiddenException("Bạn không có quyền thanh toán đơn này.", ErrorCodes.PaymentForbidden);
        }

        if (booking.Status != "PENDING")
        {
            throw new BadRequestException("Đơn đặt sân này không ở trạng thái chờ thanh toán.", ErrorCodes.PaymentInvalidOrderStatus);
        }

        return new PaymentRequest(
            booking.Id,
            ServiceType,
            userId,
            booking.TotalPrice,
            $"Thanh toan dat san SportConnect booking: {booking.Id}",
            ipAddress);
    }

    public async Task<PaymentProcessResult> CompleteOrderAsync(
        Guid referenceId,
        long paidAmountTimes100,
        string transactionId,
        bool isSuccess,
        bool allowCommit)
    {
        var orderId = referenceId.ToString();
        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(referenceId);
        if (booking == null)
        {
            return Result("01", "Order not found", "fail", orderId);
        }

        var expectedAmount = (long)Math.Round(booking.TotalPrice * 100, MidpointRounding.AwayFromZero);
        if (paidAmountTimes100 != expectedAmount)
        {
            return Result("04", "Invalid amount", "fail", orderId);
        }

        if (booking.Status == "CONFIRMED")
        {
            return Result("02", "Order already confirmed", isSuccess ? "success" : "fail", orderId);
        }

        if (booking.Status != "PENDING")
        {
            return Result("02", "Order status invalid", "fail", orderId);
        }

        if (!isSuccess)
        {
            return Result("00", "Confirm Success", "fail", orderId);
        }

        if (!allowCommit)
        {
            return Result("00", "Confirm Success", "pending", orderId);
        }

        booking.Status = "CONFIRMED";
        booking.ReceiptUrl = transactionId;
        _unitOfWork.Repository<Booking>().Update(booking);
        await _unitOfWork.CompleteAsync();

        return Result("00", "Confirm Success", "success", orderId);
    }

    private static PaymentProcessResult Result(string rspCode, string message, string redirectStatus, string orderId) =>
        new()
        {
            RspCode = rspCode,
            Message = message,
            RedirectStatus = redirectStatus,
            OrderId = orderId
        };
}
