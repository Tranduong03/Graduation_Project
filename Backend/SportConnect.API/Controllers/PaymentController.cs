using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SportConnect.Application.Options;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly VnPaySettings _vnPaySettings;
    private readonly IWebHostEnvironment _env;

    public PaymentController(
        IPaymentService paymentService,
        IOptions<VnPaySettings> vnPayOptions,
        IWebHostEnvironment env)
    {
        _paymentService = paymentService;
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

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrEmpty(ipAddress) || ipAddress == "::1")
        {
            ipAddress = "127.0.0.1";
        }

        var url = await _paymentService.CreatePaymentUrlAsync("VNPay", "Booking", bookingId, userId.Value, ipAddress);
        return Ok(new { isSuccess = true, paymentUrl = url });
    }

    [HttpGet("vnpay-ipn")]
    [AllowAnonymous]
    public async Task<IActionResult> VnPayIpn()
    {
        var queryParams = ExtractQueryParams();
        var result = await _paymentService.HandleCallbackAsync("VNPay", queryParams, allowCommit: true);
        return Ok(new { RspCode = result.RspCode, Message = result.Message });
    }

    [HttpGet("vnpay-callback")]
    [AllowAnonymous]
    public async Task<IActionResult> VnPayCallback()
    {
        var frontendResultUrl = _vnPaySettings.FrontendResultUrl;
        if (string.IsNullOrWhiteSpace(frontendResultUrl) ||
            frontendResultUrl.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
            !Uri.TryCreate(frontendResultUrl, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException("Missing or invalid configuration: VnPaySettings:FrontendResultUrl");
        }

        var queryParams = ExtractQueryParams();
        var allowReturnUrlConfirm = _env.IsDevelopment() || _vnPaySettings.AllowReturnUrlConfirm;
        var result = await _paymentService.HandleCallbackAsync("VNPay", queryParams, allowCommit: allowReturnUrlConfirm);

        var statusParam = result.RedirectStatus;
        var bookingIdParam = Uri.EscapeDataString(result.OrderId);
        return Redirect($"{frontendResultUrl}?status={statusParam}&bookingId={bookingIdParam}");
    }

    private Dictionary<string, string> ExtractQueryParams()
    {
        var queryParams = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in Request.Query.Keys)
        {
            queryParams[key] = Request.Query[key].ToString();
        }
        return queryParams;
    }
}
