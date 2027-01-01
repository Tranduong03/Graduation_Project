namespace SportConnect.Application.DTOs.Owner;

public class CreateOwnerBookingDto
{
    public Guid CourtId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Tùy chọn: ID tài khoản khách đã có trong hệ thống. Nếu để trống và có CustomerPhone, hệ thống tự đối chiếu theo SĐT.
    /// </summary>
    public Guid? BookerId { get; set; }

    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? Note { get; set; }

    /// <summary>
    /// Trạng thái khởi tạo: CONFIRMED (mặc định cho khách đặt tại quầy) hoặc PENDING / HOLDING.
    /// </summary>
    public string Status { get; set; } = "CONFIRMED";
}

public class UpdateVenueStatusDto
{
    /// <summary>
    /// Trạng thái mong muốn: ACTIVE hoặc INACTIVE.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}
