using SportConnect.Application.DTOs.Owner;

namespace SportConnect.Application.Interfaces.Services;

public interface IOwnerOperationsService
{
    // Inventory
    Task<List<VenueProductDto>> GetProductsAsync(Guid venueId, Guid ownerId);
    Task<VenueProductDto> CreateProductAsync(Guid venueId, Guid ownerId, CreateVenueProductDto dto);
    Task<VenueProductDto> UpdateProductAsync(Guid venueId, Guid productId, Guid ownerId, UpdateVenueProductDto dto);
    Task<VenueProductDto> RestockProductAsync(Guid venueId, Guid productId, Guid ownerId, int quantity);
    Task<bool> DeleteProductAsync(Guid venueId, Guid productId, Guid ownerId);

    // POS
    Task<List<PosOrderDto>> GetPosOrdersAsync(Guid venueId, Guid ownerId, string? status = null);
    Task<PosOrderDto> CreatePosOrderAsync(Guid venueId, Guid ownerId, CreatePosOrderDto dto);
    Task<PosOrderDto> UpdatePosOrderStatusAsync(Guid venueId, Guid orderId, Guid ownerId, string status);

    // Vouchers
    Task<List<VoucherDto>> GetVouchersAsync(Guid venueId, Guid ownerId);
    Task<VoucherDto> CreateVoucherAsync(Guid venueId, Guid ownerId, CreateVoucherDto dto);
    Task<VoucherDto> ToggleVoucherAsync(Guid venueId, Guid voucherId, Guid ownerId);
    Task<bool> DeleteVoucherAsync(Guid venueId, Guid voucherId, Guid ownerId);
    Task<ValidateVoucherResultDto> ValidateVoucherAsync(Guid venueId, ValidateVoucherRequestDto dto);

    // Monthly Contracts
    Task<List<MonthlyContractDto>> GetMonthlyContractsAsync(Guid venueId, Guid ownerId);
    Task<MonthlyContractDto> CreateMonthlyContractAsync(Guid venueId, Guid ownerId, CreateMonthlyContractDto dto);
    Task<MonthlyContractDto> UpdateMonthlyContractStatusAsync(Guid venueId, Guid contractId, Guid ownerId, string status, string? cancelReason = null);
    Task<MonthlyContractInvoiceDto> GetMonthlyContractInvoiceAsync(Guid venueId, Guid contractId, Guid ownerId);

    // Customers & Analytics
    Task<List<OwnerCustomerDto>> GetCustomersAsync(Guid venueId, Guid ownerId, string? search = null);
    Task<OwnerAnalyticsDto> GetAnalyticsAsync(Guid venueId, Guid ownerId, DateTime? from = null, DateTime? to = null);
}
