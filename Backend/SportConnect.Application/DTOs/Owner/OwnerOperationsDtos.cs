namespace SportConnect.Application.DTOs.Owner;

// --- Inventory ---
public class VenueProductDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int Stock { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellPrice { get; set; }
    public int LowStockAlert { get; set; }
    public bool IsLowStock => Stock <= LowStockAlert;
}

public class CreateVenueProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Đồ uống";
    public int Stock { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellPrice { get; set; }
    public int LowStockAlert { get; set; } = 5;
}

public class UpdateVenueProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Đồ uống";
    public decimal CostPrice { get; set; }
    public decimal SellPrice { get; set; }
    public int LowStockAlert { get; set; } = 5;
}

public class RestockProductDto
{
    public int Quantity { get; set; }
}

// --- POS ---
public class PosOrderItemDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

public class PosOrderDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public Guid? CourtId { get; set; }
    public string? CourtName { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalCost { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<PosOrderItemDto> Items { get; set; } = new();
}

public class CreatePosOrderItemDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

public class CreatePosOrderDto
{
    public Guid? CourtId { get; set; }
    public Guid? BookingId { get; set; }
    public string Status { get; set; } = "PAID";
    public string? Note { get; set; }
    public List<CreatePosOrderItemDto> Items { get; set; } = new();
}

public class UpdatePosOrderStatusDto
{
    public string Status { get; set; } = string.Empty;
}

// --- Voucher ---
public class VoucherDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public string Code { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
    public int MaxUse { get; set; }
    public int UsedCount { get; set; }
    public DateTime ExpiryDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsExpired { get; set; }
}

public class CreateVoucherDto
{
    public string Code { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
    public int MaxUse { get; set; } = 100;
    public DateTime ExpiryDate { get; set; }
}

public class ValidateVoucherRequestDto
{
    public string Code { get; set; } = string.Empty;
    public decimal OrderAmount { get; set; }
}

public class ValidateVoucherResultDto
{
    public bool IsValid { get; set; }
    public string Code { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
}

// --- Monthly Contract ---
public class MonthlyContractDto
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public Guid CourtId { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public Guid? BookerId { get; set; }
    public bool IsLinkedAccount { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public List<int> DaysOfWeek { get; set; } = new();
    public List<string> SelectedDates { get; set; } = new();
    public string StartHour { get; set; } = string.Empty;
    public string EndHour { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalPrice { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = string.Empty;
    public int GeneratedBookingsCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateMonthlyContractDto
{
    public Guid CourtId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public List<int> DaysOfWeek { get; set; } = new();
    public List<DateTime>? SelectedDates { get; set; }
    public string StartHour { get; set; } = "18:00";
    public string EndHour { get; set; } = "20:00";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalPrice { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = "PENDING";
}

public class UpdateMonthlyContractStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string? CancelReason { get; set; }
}

public class MonthlyContractSessionInvoiceDto
{
    public Guid BookingId { get; set; }
    public int OrderNumber { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CancelReason { get; set; }
}

public class MonthlyContractInvoiceDto
{
    public Guid ContractId { get; set; }
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string VenueAddress { get; set; } = string.Empty;
    public string? VenuePhone { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public bool IsLinkedAccount { get; set; }
    public string StartHour { get; set; } = string.Empty;
    public string EndHour { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public decimal OriginalTotalPrice { get; set; }
    public decimal ActiveCourtAmount { get; set; }
    public decimal PosAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public List<MonthlyContractSessionInvoiceDto> Sessions { get; set; } = new();
    public List<SportConnect.Application.DTOs.Public.InvoicePosItemDto> PosItems { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

// --- Customers ---
public class OwnerCustomerDto
{
    public Guid? UserId { get; set; }
    public bool IsLinkedAccount { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int TotalBookings { get; set; }
    public decimal TotalSpend { get; set; }
    public string Tier { get; set; } = "Đồng";
    public DateTime? LastBookingAt { get; set; }
}

// --- Analytics ---
public class OwnerAnalyticsDailyDto
{
    public string Date { get; set; } = string.Empty;
    public decimal BookingRevenue { get; set; }
    public decimal PosRevenue { get; set; }
    public int BookingsCount { get; set; }
}

public class OwnerAnalyticsDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal BookingRevenue { get; set; }
    public decimal PosRevenue { get; set; }
    public decimal PosCost { get; set; }
    public decimal MonthlyContractRevenue { get; set; }
    public decimal TotalRevenue => BookingRevenue + PosRevenue + MonthlyContractRevenue;
    public decimal EstimatedProfit => TotalRevenue - PosCost;
    public int TotalBookings { get; set; }
    public int TotalPosOrders { get; set; }
    public List<OwnerAnalyticsDailyDto> DailySeries { get; set; } = new();
}
