using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SportConnect.Application.DTOs.Admin;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Core.Utilities;
using SportConnect.Infrastructure.Persistence.Context;

namespace SportConnect.Infrastructure.Services;

public class VenueReportService : IVenueReportService
{
    private readonly MyDbContext _db;
    private readonly INotificationService? _notificationService;

    public VenueReportService(MyDbContext db, INotificationService? notificationService = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
        _notificationService = notificationService;
    }

    public async Task<VenueReportDto> CreateReportAsync(Guid reporterId, CreateVenueReportDto dto)
    {
        if (!ReportConstants.IsValidCategory(dto.Category))
        {
            throw new BadRequestException("Danh mục báo cáo/góp ý không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(dto.Description))
        {
            throw new BadRequestException("Vui lòng nhập nội dung chi tiết báo cáo hoặc góp ý.");
        }

        var category = dto.Category.Trim().ToUpperInvariant();
        var venueId = dto.VenueId;
        var bookingId = dto.BookingId;

        if (category == ReportConstants.CategoryUnfairCancel && !bookingId.HasValue)
        {
            throw new BadRequestException(
                "Báo cáo hủy đơn vô cớ bắt buộc phải đính kèm đơn đặt sân liên quan.",
                ErrorCodes.ReportBookingRequired);
        }

        if (bookingId.HasValue)
        {
            var booking = await _db.Bookings
                .AsNoTracking()
                .Include(b => b.Court)
                .FirstOrDefaultAsync(b => b.Id == bookingId.Value);

            if (booking == null)
            {
                throw new NotFoundException("Không tìm thấy đơn đặt sân liên quan.", ErrorCodes.BookingNotFound);
            }

            if (booking.BookerId != reporterId)
            {
                throw new ForbiddenException("Bạn chỉ có thể báo cáo đơn đặt sân của chính mình.", ErrorCodes.BookingForbidden);
            }

            if (venueId.HasValue && booking.Court != null && booking.Court.VenueId != venueId.Value)
            {
                throw new BadRequestException("Đơn đặt sân không thuộc cơ sở sân bạn đã chọn.");
            }

            venueId ??= booking.Court?.VenueId;
        }

        Venue? venue = null;
        if (venueId.HasValue)
        {
            venue = await _db.Venues
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == venueId.Value);
            if (venue == null)
            {
                throw new NotFoundException("Không tìm thấy cơ sở sân được báo cáo.", ErrorCodes.AdminVenueNotFound);
            }

            var hasDuplicateOpen = await _db.VenueReports
                .AsNoTracking()
                .AnyAsync(r =>
                    r.ReporterId == reporterId &&
                    r.VenueId == venueId &&
                    r.BookingId == bookingId &&
                    (r.Status == ReportConstants.StatusOpen || r.Status == ReportConstants.StatusInvestigating));

            if (hasDuplicateOpen)
            {
                throw new BadRequestException(
                    "Bạn đã có một báo cáo đang chờ xử lý cho cơ sở sân/đơn đặt này.",
                    ErrorCodes.ReportDuplicateOpen);
            }
        }

        var cleanedEvidence = (dto.EvidenceUrls ?? [])
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.Trim())
            .Distinct()
            .ToList();

        if (cleanedEvidence.Any(url => !UrlValidator.IsSafeHttpUrl(url)))
        {
            throw new BadRequestException("Đường dẫn ảnh minh chứng không hợp lệ (chỉ chấp nhận URL http/https).");
        }

        var report = new VenueReport
        {
            Id = Guid.NewGuid(),
            ReporterId = reporterId,
            VenueId = venueId,
            BookingId = bookingId,
            MatchId = dto.MatchId,
            Category = category,
            Description = dto.Description.Trim(),
            EvidenceUrlsJson = cleanedEvidence.Count > 0 ? JsonSerializer.Serialize(cleanedEvidence) : null,
            Status = ReportConstants.StatusOpen,
            CreatedAt = DateTime.UtcNow
        };

        _db.VenueReports.Add(report);
        await _db.SaveChangesAsync();

        var reporter = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == reporterId);

        return MapToDto(report, reporter, venue);
    }

    public async Task<List<VenueReportDto>> GetMyReportsAsync(Guid reporterId)
    {
        var reports = await _db.VenueReports
            .AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.Venue)
            .Where(r => r.ReporterId == reporterId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return reports.Select(r => MapToDto(r, r.Reporter, r.Venue)).ToList();
    }

    public async Task<(List<VenueReportDto> Items, int TotalCount)> GetReportsPagedAsync(
        string? status,
        string? category,
        Guid? venueId,
        int page,
        int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var query = _db.VenueReports
            .AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.Venue)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(r => r.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(category) && !string.Equals(category, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedCategory = category.Trim().ToUpperInvariant();
            query = query.Where(r => r.Category == normalizedCategory);
        }

        if (venueId.HasValue)
        {
            query = query.Where(r => r.VenueId == venueId.Value);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items.Select(r => MapToDto(r, r.Reporter, r.Venue)).ToList(), total);
    }

    public async Task<VenueReportDto> ResolveReportAsync(Guid reportId, Guid adminId, ResolveVenueReportDto dto)
    {
        if (!ReportConstants.IsValidStatus(dto.Status))
        {
            throw new BadRequestException("Trạng thái xử lý báo cáo không hợp lệ.");
        }

        var report = await _db.VenueReports
            .Include(r => r.Reporter)
            .Include(r => r.Venue)
            .FirstOrDefaultAsync(r => r.Id == reportId);

        if (report == null)
        {
            throw new NotFoundException("Không tìm thấy báo cáo/khiếu nại.", ErrorCodes.ReportNotFound);
        }

        var nextStatus = dto.Status.Trim().ToUpperInvariant();
        report.Status = nextStatus;
        report.AdminNote = string.IsNullOrWhiteSpace(dto.AdminNote) ? report.AdminNote : dto.AdminNote.Trim();

        if (nextStatus == ReportConstants.StatusResolved || nextStatus == ReportConstants.StatusDismissed)
        {
            report.ResolvedByAdminId = adminId == Guid.Empty ? null : adminId;
            report.ResolvedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        if (_notificationService != null)
        {
            var statusLabel = nextStatus switch
            {
                ReportConstants.StatusInvestigating => "đang được xác minh",
                ReportConstants.StatusResolved => "đã được giải quyết",
                ReportConstants.StatusDismissed => "đã bị từ chối/đóng",
                _ => "đã được cập nhật"
            };

            var noteSuffix = string.IsNullOrWhiteSpace(report.AdminNote)
                ? string.Empty
                : $" Ghi chú từ Admin: {report.AdminNote}";

            await _notificationService.CreateNotificationAsync(
                report.ReporterId,
                "Cập nhật xử lý phản ánh/khiếu nại",
                $"Báo cáo của bạn {statusLabel}.{noteSuffix}");
        }

        return MapToDto(report, report.Reporter, report.Venue);
    }

    private static VenueReportDto MapToDto(VenueReport report, User? reporter, Venue? venue)
    {
        List<string> evidenceUrls = [];
        if (!string.IsNullOrWhiteSpace(report.EvidenceUrlsJson))
        {
            try
            {
                evidenceUrls = JsonSerializer.Deserialize<List<string>>(report.EvidenceUrlsJson) ?? [];
            }
            catch
            {
                evidenceUrls = [];
            }
        }

        return new VenueReportDto
        {
            Id = report.Id,
            ReporterId = report.ReporterId,
            ReporterName = reporter?.FullName ?? reporter?.Username ?? "Người dùng",
            ReporterEmail = reporter?.Email,
            VenueId = report.VenueId,
            VenueName = venue?.Name,
            VenueStatus = venue?.Status,
            BookingId = report.BookingId,
            MatchId = report.MatchId,
            Category = report.Category,
            Description = report.Description,
            EvidenceUrls = evidenceUrls,
            Status = report.Status,
            AdminNote = report.AdminNote,
            ResolvedByAdminId = report.ResolvedByAdminId,
            CreatedAt = report.CreatedAt,
            ResolvedAt = report.ResolvedAt
        };
    }
}
