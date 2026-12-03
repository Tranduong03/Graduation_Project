using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SportConnect.Application.Interfaces;
using SportConnect.Application.Options;
using SportConnect.Core.Entities;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SportConnect.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PaymentController : ControllerBase
{
    private readonly IVnPayService _vnPayService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly VnPaySettings _vnPaySettings;
    private readonly IWebHostEnvironment _env;

    public PaymentController(
        IVnPayService vnPayService,
        IUnitOfWork unitOfWork,
        IOptions<VnPaySettings> vnPayOptions,
        IWebHostEnvironment env)
    {
        _vnPayService = vnPayService;
        _unitOfWork = unitOfWork;
        _vnPaySettings = vnPayOptions.Value;
        _env = env;
    }

    private Guid? GetUserIdOrNull()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idClaim, out var userId) ? userId : null;
    }

    [HttpGet("vnpay/{bookingId:guid}")]
    [Authorize]
    public async Task<IActionResult> CreateVnPayUrl(Guid bookingId)
    {
        var userId = GetUserIdOrNull();
        if (userId == null)
        {
            return Unauthorized();
        }

        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId);
        if (booking == null)
        {
            return NotFound(new { isSuccess = false, message = "Không tìm thấy đơn đặt sân." });
        }

        if (booking.BookerId != userId.Value)
        {
            return Forbid();
        }

        if (booking.Status != "PENDING")
        {
            return BadRequest(new { isSuccess = false, message = "Đơn đặt sân này không ở trạng thái chờ thanh toán." });
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrEmpty(ipAddress) || ipAddress == "::1")
        {
            ipAddress = "127.0.0.1";
        }

        var url = _vnPayService.CreatePaymentUrl(booking, ipAddress);
        return Ok(new { isSuccess = true, paymentUrl = url });
    }

    [HttpGet("vnpay-ipn")]
    [AllowAnonymous]
    public async Task<IActionResult> VnPayIpn()
    {
        var queryParams = ExtractQueryParams();
        var result = await ProcessVnPayCallbackAsync(queryParams, allowCommit: true);
        return Ok(new { RspCode = result.RspCode, Message = result.Message });
    }

    [HttpGet("vnpay-callback")]
    [AllowAnonymous]
    public async Task<IActionResult> VnPayCallback()
    {
        var queryParams = ExtractQueryParams();
        var allowReturnUrlConfirm = _env.IsDevelopment() || _vnPaySettings.AllowReturnUrlConfirm;
        var result = await ProcessVnPayCallbackAsync(queryParams, allowCommit: allowReturnUrlConfirm);

        var frontendResultUrl = _vnPaySettings.FrontendResultUrl;
        if (string.IsNullOrWhiteSpace(frontendResultUrl))
        {
            throw new InvalidOperationException("Missing required configuration: VnPaySettings:FrontendResultUrl");
        }

        var statusParam = result.RedirectStatus;
        var bookingIdParam = Uri.EscapeDataString(result.OrderId);
        return Redirect($"{frontendResultUrl}?status={statusParam}&bookingId={bookingIdParam}");
    }

    private Dictionary<string, string> ExtractQueryParams()
    {
        var queryParams = new Dictionary<string, string>();
        foreach (var key in Request.Query.Keys)
        {
            queryParams[key] = Request.Query[key].ToString();
        }
        return queryParams;
    }

    private async Task<(string RspCode, string Message, string RedirectStatus, string OrderId)> ProcessVnPayCallbackAsync(
        Dictionary<string, string> queryParams,
        bool allowCommit)
    {
        var response = _vnPayService.ExecutePayment(queryParams);
        var orderIdText = response.OrderId ?? string.Empty;

        if (!response.IsValidSignature)
        {
            return ("97", "Invalid signature", "fail", orderIdText);
        }

        var expectedTmnCode = _vnPaySettings.TmnCode;
        if (string.IsNullOrWhiteSpace(expectedTmnCode) ||
            !string.Equals(response.TmnCode, expectedTmnCode, StringComparison.Ordinal))
        {
            return ("97", "Invalid TmnCode", "fail", orderIdText);
        }

        if (!Guid.TryParse(response.OrderId, out var bookingId))
        {
            return ("01", "Order not found", "fail", orderIdText);
        }

        var booking = await _unitOfWork.Repository<Booking>().GetByIdAsync(bookingId);
        if (booking == null)
        {
            return ("01", "Order not found", "fail", bookingId.ToString());
        }

        var expectedAmount = (long)Math.Round(booking.TotalPrice * 100, MidpointRounding.AwayFromZero);
        if (response.Amount != expectedAmount)
        {
            return ("04", "Invalid amount", "fail", bookingId.ToString());
        }

        if (booking.Status == "CONFIRMED")
        {
            return ("02", "Order already confirmed", response.Success ? "success" : "fail", bookingId.ToString());
        }

        if (booking.Status != "PENDING")
        {
            return ("02", "Order status invalid", "fail", bookingId.ToString());
        }

        if (!response.Success)
        {
            return ("00", "Confirm Success", "fail", bookingId.ToString());
        }

        if (!allowCommit)
        {
            return ("00", "Confirm Success", "pending", bookingId.ToString());
        }

        booking.Status = "CONFIRMED";
        booking.ReceiptUrl = response.TransactionId;
        _unitOfWork.Repository<Booking>().Update(booking);
        await _unitOfWork.CompleteAsync();

        return ("00", "Confirm Success", "success", bookingId.ToString());
    }
}
