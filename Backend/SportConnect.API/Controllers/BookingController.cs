using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Core.Constants;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/bookings")]
public class BookingController : BaseApiController
{
    private readonly IBookingService _bookingService;
    private readonly IOwnerBookingService _ownerBookingService;
    private readonly ISlotHoldService _slotHoldService;

    public BookingController(
        IBookingService bookingService,
        IOwnerBookingService ownerBookingService,
        ISlotHoldService slotHoldService)
    {
        _bookingService = bookingService;
        _ownerBookingService = ownerBookingService;
        _slotHoldService = slotHoldService;
    }

    // Public endpoint for viewing availability without logging in
    [HttpGet("venues/{venueId}/availability")]
    public async Task<IActionResult> GetAvailability(Guid venueId, [FromQuery] DateTime date)
    {
        var currentUserId = TryGetUserId();
        var result = await _bookingService.GetAvailabilityAsync(venueId, date, currentUserId);
        return OkResponse(result);
    }

    [HttpPost("holds")]
    [Authorize]
    [EnableRateLimiting("booking-write")]
    public async Task<IActionResult> HoldSlots([FromBody] CreateSlotHoldDto dto, CancellationToken cancellationToken)
    {
        var result = await _slotHoldService.HoldSlotsAsync(GetUserId(), dto, cancellationToken);
        return OkResponse(result, "Đã giữ chỗ khung giờ trong 3 phút.");
    }

    [HttpDelete("holds")]
    [HttpPost("holds/release")]
    [Authorize]
    public async Task<IActionResult> ReleaseSlots([FromBody] ReleaseSlotHoldDto dto, CancellationToken cancellationToken)
    {
        await _slotHoldService.ReleaseSlotsAsync(GetUserId(), dto, cancellationToken);
        return OkMessage("Đã hủy giữ chỗ khung giờ.");
    }

    [HttpPost]
    [Authorize]
    [EnableRateLimiting("booking-write")]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto dto)
    {
        var booking = await _bookingService.CreateBookingAsync(GetUserId(), dto);
        return OkResponse(booking, "Đã tạo đơn giữ chỗ. Vui lòng hoàn tất thanh toán trong 3 phút!");
    }

    [HttpPost("{id:guid}/confirm-payment")]
    [Authorize]
    [EnableRateLimiting("booking-write")]
    public async Task<IActionResult> ConfirmPayment(Guid id, [FromBody] ConfirmBookingPaymentDto? dto = null)
    {
        var booking = await _bookingService.ConfirmBookingPaymentAsync(id, GetUserId(), dto);
        return OkResponse(booking, "Xác nhận thanh toán thành công!");
    }

    [HttpGet("my-bookings")]
    [Authorize]
    public async Task<IActionResult> GetMyBookings()
    {
        var bookings = await _bookingService.GetMyBookingsAsync(GetUserId());
        return OkResponse(bookings);
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> GetBookingById(Guid id)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var booking = await _bookingService.GetBookingByIdAsync(id, GetUserId(), isAdmin);
        return OkResponse(booking);
    }

    [HttpGet("{id:guid}/invoice")]
    [Authorize]
    public async Task<IActionResult> GetBookingInvoice(Guid id)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var invoice = await _bookingService.GetBookingInvoiceAsync(id, GetUserId(), isAdmin);
        return OkResponse(invoice);
    }

    [HttpPut("{id:guid}/cancel")]
    [HttpPost("{id:guid}/cancel")]
    [Authorize]
    [EnableRateLimiting("booking-write")]
    public async Task<IActionResult> CancelBooking(Guid id)
    {
        await _bookingService.CancelBookingAsync(id, GetUserId());
        return OkMessage("Hủy đơn đặt sân thành công.");
    }

    // Owner endpoints
    [HttpGet("owner")]
    [Authorize(Roles = AppRoles.Owner)]
    public async Task<IActionResult> GetOwnerBookings()
    {
        var bookings = await _ownerBookingService.GetOwnerBookingsAsync(GetUserId());
        return OkResponse(bookings);
    }

    [HttpPost("owner")]
    [Authorize(Roles = AppRoles.Owner)]
    [EnableRateLimiting("booking-write")]
    public async Task<IActionResult> CreateOwnerBooking([FromBody] CreateOwnerBookingDto dto)
    {
        var booking = await _ownerBookingService.CreateOwnerBookingAsync(GetUserId(), dto);
        return OkResponse(booking, "Tạo đơn đặt sân hộ khách thành công!");
    }

    [HttpPut("owner/{id}/status")]
    [Authorize(Roles = AppRoles.Owner)]
    public async Task<IActionResult> UpdateBookingStatus(Guid id, [FromBody] UpdateBookingStatusRequest req)
    {
        var success = await _ownerBookingService.UpdateBookingStatusAsync(id, GetUserId(), req.Status, req.CancelReason);
        if (!success) return FailBadRequest("Không thể cập nhật trạng thái đơn đặt sân");
        return OkMessage("Cập nhật thành công");
    }

    [HttpGet("owner/stats")]
    [Authorize(Roles = AppRoles.Owner)]
    public async Task<IActionResult> GetOwnerStats()
    {
        var stats = await _ownerBookingService.GetOwnerDashboardStatsAsync(GetUserId());
        return OkResponse(stats);
    }
}

public class UpdateBookingStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? CancelReason { get; set; }
}
