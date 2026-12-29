namespace SportConnect.Application.DTOs.Public;

public class InvoicePosItemDto
{
    public Guid PosOrderId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
    public string OrderStatus { get; set; } = string.Empty;
}

public class BookingInvoiceDto
{
    public Guid BookingId { get; set; }
    public int OrderNumber { get; set; }
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string VenueAddress { get; set; } = string.Empty;
    public string? VenuePhone { get; set; }
    public string? VenueBankName { get; set; }
    public string? VenueBankAccountNumber { get; set; }
    public string? VenueBankAccountName { get; set; }
    public string? VenueBankQrUrl { get; set; }
    public Guid CourtId { get; set; }
    public string CourtName { get; set; } = string.Empty;
    public string SportType { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CustomerAvatarUrl { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CancelReason { get; set; }
    public string? ReceiptUrl { get; set; }
    public Guid? MonthlyContractId { get; set; }
    public bool CreatedByOwner { get; set; }
    public bool HasMatch { get; set; }
    public Guid? MatchId { get; set; }
    public decimal BasePrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal CourtAmount { get; set; }
    public List<InvoicePosItemDto> PosItems { get; set; } = new();
    public decimal PosAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public DateTime CreatedAt { get; set; }
}
