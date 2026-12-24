namespace SportConnect.Application.Options;

public class BookingHoldSettings
{
    public const string SectionName = "BookingHoldSettings";

    /// <summary>
    /// Thời gian giữ chỗ & đếm ngược thanh toán mặc định (giây). Mặc định: 180s (3 phút).
    /// </summary>
    public int HoldDurationSeconds { get; set; } = 180;

    /// <summary>
    /// Chu kỳ worker kiểm tra và tự động giải phóng/hủy đơn quá hạn (giây).
    /// </summary>
    public int CleanupIntervalSeconds { get; set; } = 10;
}
