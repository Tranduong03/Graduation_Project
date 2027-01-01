export type ReportCategory =
  | 'FRAUD'
  | 'UNFAIR_CANCEL'
  | 'FAKE_VENUE'
  | 'QUALITY'
  | 'GENERAL_FEEDBACK'
  | 'OTHER';

export type ReportStatus = 'OPEN' | 'INVESTIGATING' | 'RESOLVED' | 'DISMISSED';

export interface CreateVenueReportDto {
  venueId?: string | null;
  bookingId?: string | null;
  matchId?: string | null;
  category: ReportCategory;
  description: string;
  evidenceUrls?: string[];
}

export interface VenueReportDto {
  id: string;
  reporterId: string;
  reporterName: string;
  reporterEmail?: string | null;
  venueId?: string | null;
  venueName?: string | null;
  venueStatus?: string | null;
  bookingId?: string | null;
  matchId?: string | null;
  category: ReportCategory | string;
  description: string;
  evidenceUrls: string[];
  status: ReportStatus | string;
  adminNote?: string | null;
  resolvedByAdminId?: string | null;
  createdAt: string;
  resolvedAt?: string | null;
}

export const REPORT_CATEGORY_LABELS: Record<string, string> = {
  FRAUD: 'Lừa đảo / Gian lận chuyển khoản',
  UNFAIR_CANCEL: 'Chủ sân hủy đơn vô cớ',
  FAKE_VENUE: 'Sân giả / Sai thông tin',
  QUALITY: 'Chất lượng sân & thái độ phục vụ',
  GENERAL_FEEDBACK: 'Góp ý chung hệ thống',
  OTHER: 'Vi phạm / Vấn đề khác',
};

export const REPORT_STATUS_LABELS: Record<string, string> = {
  OPEN: 'Đang chờ tiếp nhận',
  INVESTIGATING: 'Admin đang xác minh',
  RESOLVED: 'Đã giải quyết',
  DISMISSED: 'Đã đóng / Từ chối',
};
