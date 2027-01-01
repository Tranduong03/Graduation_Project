namespace SportConnect.Core.Entities;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? BookerId { get; set; }
    public Guid? CreatedByOwnerId { get; set; }
    public Guid CourtId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public Guid? VoucherId { get; set; }
    public Guid? MonthlyContractId { get; set; }
    public string? ReceiptUrl { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? Note { get; set; }
    public string? CancelReason { get; set; }
    public Guid? CancelledByUserId { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? MetadataJson { get; set; }

    /// <summary>
    /// Trạng thái: HOLDING, PENDING, CONFIRMED, CANCELLED
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Thời điểm hết hạn giữ chỗ (UTC) cho đơn ở trạng thái HOLDING.
    /// </summary>
    public DateTime? HoldExpiresAt { get; set; }

    public int OrderNumber { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User? Booker { get; set; }
    public Court Court { get; set; } = null!;
    public Match? Match { get; set; }
    public Review? Review { get; set; }
}