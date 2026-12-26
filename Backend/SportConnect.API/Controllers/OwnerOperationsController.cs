using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;

namespace SportConnect.API.Controllers;

[Route("api/owner/venues/{venueId:guid}")]
[Authorize(Roles = AppRoles.Owner)]
public class OwnerOperationsController : BaseApiController
{
    private readonly IOwnerOperationsService _opsService;

    public OwnerOperationsController(IOwnerOperationsService opsService)
    {
        _opsService = opsService;
    }

    // --- Inventory ---
    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(Guid venueId)
        => OkResponse(await _opsService.GetProductsAsync(venueId, GetUserId()));

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct(Guid venueId, [FromBody] CreateVenueProductDto dto)
        => OkResponse(await _opsService.CreateProductAsync(venueId, GetUserId(), dto), "Thêm sản phẩm vào kho thành công!");

    [HttpPut("products/{productId:guid}")]
    public async Task<IActionResult> UpdateProduct(Guid venueId, Guid productId, [FromBody] UpdateVenueProductDto dto)
        => OkResponse(await _opsService.UpdateProductAsync(venueId, productId, GetUserId(), dto), "Cập nhật sản phẩm thành công!");

    [HttpPost("products/{productId:guid}/restock")]
    public async Task<IActionResult> RestockProduct(Guid venueId, Guid productId, [FromBody] RestockProductDto dto)
        => OkResponse(await _opsService.RestockProductAsync(venueId, productId, GetUserId(), dto.Quantity), "Nhập kho thành công!");

    [HttpDelete("products/{productId:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid venueId, Guid productId)
    {
        await _opsService.DeleteProductAsync(venueId, productId, GetUserId());
        return OkMessage("Đã xóa sản phẩm khỏi kho.");
    }

    // --- POS ---
    [HttpGet("pos/orders")]
    public async Task<IActionResult> GetPosOrders(Guid venueId, [FromQuery] string? status = null)
        => OkResponse(await _opsService.GetPosOrdersAsync(venueId, GetUserId(), status));

    [HttpPost("pos/orders")]
    public async Task<IActionResult> CreatePosOrder(Guid venueId, [FromBody] CreatePosOrderDto dto)
        => OkResponse(await _opsService.CreatePosOrderAsync(venueId, GetUserId(), dto), "Thanh toán hóa đơn thành công!");

    [HttpPut("pos/orders/{orderId:guid}/status")]
    public async Task<IActionResult> UpdatePosOrderStatus(Guid venueId, Guid orderId, [FromBody] UpdatePosOrderStatusDto dto)
        => OkResponse(await _opsService.UpdatePosOrderStatusAsync(venueId, orderId, GetUserId(), dto.Status), "Cập nhật trạng thái hóa đơn thành công!");

    // --- Vouchers ---
    [HttpGet("vouchers")]
    public async Task<IActionResult> GetVouchers(Guid venueId)
        => OkResponse(await _opsService.GetVouchersAsync(venueId, GetUserId()));

    [HttpPost("vouchers")]
    public async Task<IActionResult> CreateVoucher(Guid venueId, [FromBody] CreateVoucherDto dto)
        => OkResponse(await _opsService.CreateVoucherAsync(venueId, GetUserId(), dto), "Tạo mã giảm giá thành công!");

    [HttpPatch("vouchers/{voucherId:guid}/toggle")]
    public async Task<IActionResult> ToggleVoucher(Guid venueId, Guid voucherId)
        => OkResponse(await _opsService.ToggleVoucherAsync(venueId, voucherId, GetUserId()), "Cập nhật trạng thái mã giảm giá thành công!");

    [HttpDelete("vouchers/{voucherId:guid}")]
    public async Task<IActionResult> DeleteVoucher(Guid venueId, Guid voucherId)
    {
        await _opsService.DeleteVoucherAsync(venueId, voucherId, GetUserId());
        return OkMessage("Đã xóa mã giảm giá.");
    }

    [HttpPost("/api/public/venues/{venueId:guid}/vouchers/validate")]
    [AllowAnonymous]
    public async Task<IActionResult> ValidateVoucher(Guid venueId, [FromBody] ValidateVoucherRequestDto dto)
        => OkResponse(await _opsService.ValidateVoucherAsync(venueId, dto), "Mã giảm giá hợp lệ!");

    // --- Monthly Contracts ---
    [HttpGet("monthly-contracts")]
    public async Task<IActionResult> GetMonthlyContracts(Guid venueId)
        => OkResponse(await _opsService.GetMonthlyContractsAsync(venueId, GetUserId()));

    [HttpPost("monthly-contracts")]
    public async Task<IActionResult> CreateMonthlyContract(Guid venueId, [FromBody] CreateMonthlyContractDto dto)
        => OkResponse(await _opsService.CreateMonthlyContractAsync(venueId, GetUserId(), dto), "Tạo hợp đồng tháng và tự động khóa lịch thành công!");

    [HttpPut("monthly-contracts/{contractId:guid}/status")]
    public async Task<IActionResult> UpdateMonthlyContractStatus(Guid venueId, Guid contractId, [FromBody] UpdateMonthlyContractStatusDto dto)
        => OkResponse(await _opsService.UpdateMonthlyContractStatusAsync(venueId, contractId, GetUserId(), dto.Status, dto.CancelReason), "Cập nhật trạng thái hợp đồng thành công!");

    [HttpGet("monthly-contracts/{contractId:guid}/invoice")]
    public async Task<IActionResult> GetMonthlyContractInvoice(Guid venueId, Guid contractId)
        => OkResponse(await _opsService.GetMonthlyContractInvoiceAsync(venueId, contractId, GetUserId()));

    // --- Customers & Analytics ---
    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(Guid venueId, [FromQuery] string? search = null)
        => OkResponse(await _opsService.GetCustomersAsync(venueId, GetUserId(), search));

    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics(Guid venueId, [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
        => OkResponse(await _opsService.GetAnalyticsAsync(venueId, GetUserId(), from, to));
}
