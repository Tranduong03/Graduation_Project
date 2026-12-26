namespace SportConnect.Core.Entities;

public class VenueProduct
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VenueId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Đồ uống";
    public int Stock { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellPrice { get; set; }
    public int LowStockAlert { get; set; } = 5;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Venue Venue { get; set; } = null!;
}

public class PosOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VenueId { get; set; }
    public Guid? CourtId { get; set; }
    public Guid? BookingId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalCost { get; set; }

    /// <summary>
    /// PENDING, PAID, CANCELLED
    /// </summary>
    public string Status { get; set; } = "PAID";

    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Venue Venue { get; set; } = null!;
    public Court? Court { get; set; }
    public ICollection<PosOrderItem> Items { get; set; } = new List<PosOrderItem>();
}

public class PosOrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PosOrderId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }

    public PosOrder PosOrder { get; set; } = null!;
    public VenueProduct Product { get; set; } = null!;
}

public class Voucher
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VenueId { get; set; }
    public string Code { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
    public int MaxUse { get; set; } = 100;
    public int UsedCount { get; set; }
    public DateTime ExpiryDate { get; set; }

    /// <summary>
    /// ACTIVE, INACTIVE
    /// </summary>
    public string Status { get; set; } = "ACTIVE";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Venue Venue { get; set; } = null!;
}

public class MonthlyContract
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VenueId { get; set; }
    public Guid CourtId { get; set; }
    public Guid? BookerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    /// <summary>
    /// Danh sách thứ trong tuần theo System.DayOfWeek (0=CN, 1=T2..6=T7), ngăn cách bởi dấu phẩy, VD: "1,3,5"
    /// </summary>
    public string DaysOfWeek { get; set; } = string.Empty;

    /// <summary>
    /// JSON mảng ngày cụ thể chủ sân chọn trên lịch tháng (VD: ["2026-12-03","2026-12-10"])
    /// </summary>
    public string? SelectedDatesJson { get; set; }

    public TimeSpan StartHour { get; set; }
    public TimeSpan EndHour { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalPrice { get; set; }
    public string? Note { get; set; }
    public string? MetadataJson { get; set; }

    /// <summary>
    /// PENDING, PAID, CANCELLED
    /// </summary>
    public string Status { get; set; } = "PENDING";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Venue Venue { get; set; } = null!;
    public Court Court { get; set; } = null!;
}
