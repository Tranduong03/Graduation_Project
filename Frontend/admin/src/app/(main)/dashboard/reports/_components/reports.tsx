"use client";
"use no memo";

import * as React from "react";

import {
  Ban,
  Building2,
  ChevronLeft,
  ChevronRight,
  ExternalLink,
  Flag,
  ListFilter,
  MessageSquareText,
  User,
} from "lucide-react";
import { toast } from "sonner";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import apiClient from "@/lib/api-client";
import type {
  AdminVenueReportItemDto,
  AdminVenueStatusResultDto,
  ApiResponse,
  PagedResult,
} from "@/types/admin";

const STATUS_FILTER_OPTIONS = [
  { label: "Tất cả trạng thái", value: "ALL" },
  { label: "Chờ tiếp nhận", value: "OPEN" },
  { label: "Đang xác minh", value: "INVESTIGATING" },
  { label: "Đã giải quyết", value: "RESOLVED" },
  { label: "Đã đóng / Từ chối", value: "DISMISSED" },
];

const CATEGORY_FILTER_OPTIONS = [
  { label: "Tất cả danh mục", value: "ALL" },
  { label: "Lừa đảo / Gian lận", value: "FRAUD" },
  { label: "Hủy đơn vô cớ", value: "UNFAIR_CANCEL" },
  { label: "Sân giả / Sai thông tin", value: "FAKE_VENUE" },
  { label: "Chất lượng sân", value: "QUALITY" },
  { label: "Góp ý chung hệ thống", value: "GENERAL_FEEDBACK" },
  { label: "Khác", value: "OTHER" },
];

const CATEGORY_LABELS: Record<string, string> = {
  FRAUD: "Lừa đảo / Gian lận",
  UNFAIR_CANCEL: "Hủy đơn vô cớ",
  FAKE_VENUE: "Sân giả / Sai thông tin",
  QUALITY: "Chất lượng sân",
  GENERAL_FEEDBACK: "Góp ý chung hệ thống",
  OTHER: "Khác",
};

const PAGE_SIZE = 15;

function ReportStatusBadge({ status }: { readonly status: string }) {
  const norm = status.toUpperCase();
  if (norm === "OPEN") {
    return (
      <Badge variant="outline" className="border-amber-500/30 bg-amber-500/10 text-amber-600 dark:text-amber-400">
        Chờ tiếp nhận
      </Badge>
    );
  }
  if (norm === "INVESTIGATING") {
    return (
      <Badge variant="outline" className="border-blue-500/30 bg-blue-500/10 text-blue-600 dark:text-blue-400">
        Đang xác minh
      </Badge>
    );
  }
  if (norm === "RESOLVED") {
    return (
      <Badge
        variant="outline"
        className="border-emerald-500/30 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
      >
        Đã giải quyết
      </Badge>
    );
  }
  return <Badge variant="secondary">Đã đóng / Từ chối</Badge>;
}

export function Reports() {
  const [reports, setReports] = React.useState<AdminVenueReportItemDto[]>([]);
  const [totalCount, setTotalCount] = React.useState(0);
  const [totalPages, setTotalPages] = React.useState(1);
  const [page, setPage] = React.useState(1);
  const [statusFilter, setStatusFilter] = React.useState("ALL");
  const [categoryFilter, setCategoryFilter] = React.useState("ALL");
  const [isLoading, setIsLoading] = React.useState(true);

  const [selectedReport, setSelectedReport] = React.useState<AdminVenueReportItemDto | null>(null);
  const [nextStatus, setNextStatus] = React.useState("RESOLVED");
  const [adminNote, setAdminNote] = React.useState("");
  const [isSaving, setIsSaving] = React.useState(false);
  const [isSuspendingVenue, setIsSuspendingVenue] = React.useState(false);

  const fetchReports = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams({
        page: String(page),
        pageSize: String(PAGE_SIZE),
      });
      if (statusFilter !== "ALL") params.set("status", statusFilter);
      if (categoryFilter !== "ALL") params.set("category", categoryFilter);

      const res = (await apiClient.get(`/api/admin/reports?${params.toString()}`)) as unknown as ApiResponse<
        PagedResult<AdminVenueReportItemDto>
      >;

      if (res?.isSuccess && res.data) {
        setReports(res.data.items ?? []);
        setTotalCount(res.data.totalCount ?? 0);
        setTotalPages(Math.max(res.data.totalPages ?? 1, 1));
      } else {
        setReports([]);
      }
    } catch (err) {
      console.error("Failed to load reports:", err);
      toast.error("Không thể tải danh sách khiếu nại & vi phạm.");
    } finally {
      setIsLoading(false);
    }
  }, [page, statusFilter, categoryFilter]);

  React.useEffect(() => {
    void fetchReports();
  }, [fetchReports]);

  const openResolveDialog = (report: AdminVenueReportItemDto) => {
    setSelectedReport(report);
    setNextStatus(report.status === "OPEN" ? "INVESTIGATING" : report.status);
    setAdminNote(report.adminNote ?? "");
  };

  const handleSaveResolution = async () => {
    if (!selectedReport) return;
    setIsSaving(true);
    try {
      const res = (await apiClient.patch(`/api/admin/reports/${selectedReport.id}`, {
        status: nextStatus,
        adminNote: adminNote.trim() || null,
      })) as unknown as ApiResponse<AdminVenueReportItemDto>;

      if (res?.isSuccess) {
        toast.success("Đã cập nhật trạng thái báo cáo và gửi thông báo tới người phản ánh.");
        setSelectedReport(null);
        await fetchReports();
      } else {
        toast.error(res?.message || "Không thể cập nhật báo cáo.");
      }
    } catch (err) {
      console.error("Error resolving report:", err);
      toast.error("Lỗi khi cập nhật trạng thái báo cáo.");
    } finally {
      setIsSaving(false);
    }
  };

  const handleQuickSuspendVenue = async () => {
    if (!selectedReport?.venueId) return;
    const reason = adminNote.trim() || `Vi phạm theo báo cáo: ${CATEGORY_LABELS[selectedReport.category] ?? selectedReport.category}`;

    setIsSuspendingVenue(true);
    try {
      const res = (await apiClient.patch(`/api/admin/venues/${selectedReport.venueId}/status`, {
        status: "SUSPENDED",
        reason,
      })) as unknown as ApiResponse<AdminVenueStatusResultDto>;

      if (res?.isSuccess) {
        toast.success(
          `Đã đình chỉ sân "${selectedReport.venueName}". Đang giữ nguyên trạng thái ${res.data?.affectedUpcomingBookingsCount ?? 0} đơn sắp tới và đã thông báo cho các bên.`,
        );
        await fetchReports();
        setSelectedReport((prev) => (prev ? { ...prev, venueStatus: "SUSPENDED" } : prev));
      } else {
        toast.error(res?.message || "Không thể đình chỉ cơ sở sân.");
      }
    } catch (err) {
      console.error("Error suspending venue from report:", err);
      toast.error("Lỗi khi đình chỉ cơ sở sân.");
    } finally {
      setIsSuspendingVenue(false);
    }
  };

  return (
    <div className="space-y-4">
      <Card>
        <CardHeader className="border-b">
          <CardTitle className="flex items-center gap-2 text-xl leading-none">
            <Flag className="size-5 text-destructive" />
            Khiếu nại Vi phạm &amp; Góp ý Hệ thống
          </CardTitle>
          <CardDescription>
            Tiếp nhận báo cáo lừa đảo, hủy đơn vô cớ, sai thông tin sân và thực thi đình chỉ các sân vi phạm.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-wrap items-center justify-between gap-3 px-4 py-3">
          <div className="flex flex-wrap items-center gap-3">
            <Select
              value={statusFilter}
              onValueChange={(val) => {
                setStatusFilter(val);
                setPage(1);
              }}
            >
              <SelectTrigger size="sm" className="w-[210px]">
                <span className="mr-1 flex items-center gap-1 text-muted-foreground">
                  <ListFilter className="size-3.5" /> Trạng thái:
                </span>
                <SelectValue />
              </SelectTrigger>
              <SelectContent position="popper" align="start">
                <SelectGroup>
                  {STATUS_FILTER_OPTIONS.map((opt) => (
                    <SelectItem key={opt.value} value={opt.value}>
                      {opt.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>

            <Select
              value={categoryFilter}
              onValueChange={(val) => {
                setCategoryFilter(val);
                setPage(1);
              }}
            >
              <SelectTrigger size="sm" className="w-[230px]">
                <span className="mr-1 text-muted-foreground">Danh mục:</span>
                <SelectValue />
              </SelectTrigger>
              <SelectContent position="popper" align="start">
                <SelectGroup>
                  {CATEGORY_FILTER_OPTIONS.map((opt) => (
                    <SelectItem key={opt.value} value={opt.value}>
                      {opt.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </div>

          <div className="text-muted-foreground text-sm tabular-nums">
            Tổng phiếu: <span className="font-semibold text-foreground">{totalCount}</span>
          </div>
        </CardContent>
      </Card>

      {isLoading ? (
        <div className="flex items-center justify-center py-16 text-muted-foreground">
          Đang tải danh sách khiếu nại &amp; góp ý...
        </div>
      ) : reports.length === 0 ? (
        <div className="flex flex-col items-center justify-center space-y-2 rounded-lg border bg-card py-16 text-muted-foreground">
          <MessageSquareText className="size-8 text-muted-foreground/60" />
          <span>Không có phiếu khiếu nại hoặc góp ý nào khớp với bộ lọc.</span>
        </div>
      ) : (
        <>
          <div className="space-y-3">
            {reports.map((report) => (
              <Card key={report.id} className="border bg-card">
                <CardContent className="space-y-3 p-4">
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div className="flex flex-wrap items-center gap-2">
                      <Badge variant="secondary" className="font-semibold">
                        {CATEGORY_LABELS[report.category] ?? report.category}
                      </Badge>
                      <ReportStatusBadge status={report.status} />
                      {report.venueName && (
                        <Badge variant="outline" className="flex items-center gap-1">
                          <Building2 className="size-3" />
                          {report.venueName}
                          {report.venueStatus === "SUSPENDED" ? " (Đã đình chỉ)" : ""}
                        </Badge>
                      )}
                    </div>
                    <span className="text-muted-foreground text-xs">
                      {new Date(report.createdAt).toLocaleString("vi-VN")}
                    </span>
                  </div>

                  <p className="whitespace-pre-wrap text-foreground text-sm leading-relaxed">{report.description}</p>

                  {report.evidenceUrls.length > 0 && (
                    <div className="flex flex-wrap gap-2">
                      {report.evidenceUrls.map((url, idx) => (
                        <a
                          key={url}
                          href={url}
                          target="_blank"
                          rel="noreferrer"
                          className="group relative block size-16 overflow-hidden rounded-md border bg-muted"
                          title={`Mở ảnh minh chứng ${idx + 1}`}
                        >
                          <img src={url} alt={`Minh chứng ${idx + 1}`} className="size-full object-cover" />
                          <span className="absolute right-0.5 bottom-0.5 rounded bg-black/60 p-0.5 text-white opacity-0 transition group-hover:opacity-100">
                            <ExternalLink className="size-3" />
                          </span>
                        </a>
                      ))}
                    </div>
                  )}

                  {report.adminNote && (
                    <div className="rounded-md border border-emerald-500/20 bg-emerald-500/5 px-3 py-2 text-emerald-700 text-xs dark:text-emerald-300">
                      <strong>Ghi chú xử lý của Admin:</strong> {report.adminNote}
                    </div>
                  )}

                  <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-2.5 text-xs">
                    <div className="flex items-center gap-1.5 text-muted-foreground">
                      <User className="size-3.5" />
                      <span>
                        Người gửi: <strong className="text-foreground">{report.reporterName}</strong>
                        {report.reporterEmail ? ` (${report.reporterEmail})` : ""}
                      </span>
                    </div>
                    <Button size="sm" variant="default" onClick={() => openResolveDialog(report)}>
                      Xử lý / Phản hồi
                    </Button>
                  </div>
                </CardContent>
              </Card>
            ))}
          </div>

          {totalPages > 1 && (
            <div className="flex items-center justify-between rounded-lg border bg-card px-4 py-3 text-sm">
              <span className="text-muted-foreground">
                Trang {page} / {totalPages}
              </span>
              <div className="flex items-center gap-2">
                <Button
                  size="sm"
                  variant="outline"
                  disabled={page <= 1}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                >
                  <ChevronLeft className="size-4" />
                  Trước
                </Button>
                <Button
                  size="sm"
                  variant="outline"
                  disabled={page >= totalPages}
                  onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                >
                  Sau
                  <ChevronRight className="size-4" />
                </Button>
              </div>
            </div>
          )}
        </>
      )}

      <Dialog open={Boolean(selectedReport)} onOpenChange={(open) => !open && setSelectedReport(null)}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>Xử lý phiếu phản ánh / khiếu nại</DialogTitle>
            <DialogDescription>
              Cập nhật tiến độ xử lý và ghi chú phản hồi cho <strong>{selectedReport?.reporterName}</strong>.
            </DialogDescription>
          </DialogHeader>

          {selectedReport && (
            <div className="space-y-4 py-2">
              <div className="rounded-md border bg-muted/40 p-3 text-sm">
                <div className="font-semibold">
                  {CATEGORY_LABELS[selectedReport.category] ?? selectedReport.category}
                  {selectedReport.venueName ? ` — ${selectedReport.venueName}` : ""}
                </div>
                <p className="mt-1 whitespace-pre-wrap text-muted-foreground text-xs">{selectedReport.description}</p>
              </div>

              <div className="space-y-1.5">
                <label className="font-medium text-sm">Trạng thái xử lý</label>
                <Select value={nextStatus} onValueChange={setNextStatus}>
                  <SelectTrigger>
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="OPEN">Chờ tiếp nhận (OPEN)</SelectItem>
                    <SelectItem value="INVESTIGATING">Đang xác minh (INVESTIGATING)</SelectItem>
                    <SelectItem value="RESOLVED">Đã giải quyết (RESOLVED)</SelectItem>
                    <SelectItem value="DISMISSED">Từ chối / Đóng (DISMISSED)</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div className="space-y-1.5">
                <label htmlFor="report-admin-note" className="font-medium text-sm">
                  Phản hồi / Lý do xử lý của Admin
                </label>
                <Textarea
                  id="report-admin-note"
                  rows={4}
                  placeholder="Nhập kết quả xác minh hoặc biện pháp xử lý để thông báo cho người gửi..."
                  value={adminNote}
                  onChange={(e) => setAdminNote(e.target.value)}
                />
              </div>

              {selectedReport.venueId && selectedReport.venueStatus !== "SUSPENDED" && (
                <div className="flex items-center justify-between gap-3 rounded-md border border-destructive/30 bg-destructive/5 p-3">
                  <div className="text-xs">
                    <div className="font-semibold text-destructive">Hành động khẩn với cơ sở sân</div>
                    <div className="text-muted-foreground">
                      Đình chỉ ngay <strong>{selectedReport.venueName}</strong> nếu xác minh có vi phạm.
                    </div>
                  </div>
                  <Button
                    size="sm"
                    variant="destructive"
                    disabled={isSuspendingVenue}
                    onClick={() => void handleQuickSuspendVenue()}
                  >
                    <Ban className="size-3.5" />
                    {isSuspendingVenue ? "Đang đình chỉ..." : "Đình chỉ sân"}
                  </Button>
                </div>
              )}
            </div>
          )}

          <DialogFooter>
            <Button variant="outline" disabled={isSaving} onClick={() => setSelectedReport(null)}>
              Hủy
            </Button>
            <Button disabled={isSaving} onClick={() => void handleSaveResolution()}>
              {isSaving ? "Đang lưu..." : "Lưu & Gửi phản hồi"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
