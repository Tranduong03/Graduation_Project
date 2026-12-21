"use client";

import * as React from "react";
import { RefreshCw, Search } from "lucide-react";
import { toast } from "sonner";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import apiClient from "@/lib/api-client";
import type { AdminBookingItemDto, ApiResponse, PagedResult } from "@/types/admin";

const STATUS_LABELS: Record<string, { label: string; className: string }> = {
  HOLDING: { label: "Đang giữ chỗ", className: "bg-slate-100 text-slate-700" },
  PENDING: { label: "Chờ thanh toán", className: "bg-amber-100 text-amber-800" },
  CONFIRMED: { label: "Đã xác nhận", className: "bg-emerald-100 text-emerald-800" },
  COMPLETED: { label: "Hoàn thành", className: "bg-blue-100 text-blue-800" },
  CANCELLED: { label: "Đã hủy", className: "bg-rose-100 text-rose-800" },
};

const formatVnd = (amount: number) => `${new Intl.NumberFormat("vi-VN").format(amount)} đ`;

const formatDateTime = (iso: string) => {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  return d.toLocaleString("vi-VN", { hour: "2-digit", minute: "2-digit", day: "2-digit", month: "2-digit", year: "numeric" });
};

export function AdminBookings() {
  const [items, setItems] = React.useState<AdminBookingItemDto[]>([]);
  const [totalCount, setTotalCount] = React.useState(0);
  const [page, setPage] = React.useState(1);
  const [totalPages, setTotalPages] = React.useState(1);
  const [search, setSearch] = React.useState("");
  const [status, setStatus] = React.useState("All");
  const [isLoading, setIsLoading] = React.useState(true);
  const [updatingId, setUpdatingId] = React.useState<string | null>(null);

  const fetchBookings = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams({ page: String(page), pageSize: "20" });
      if (search.trim()) params.set("search", search.trim());
      if (status !== "All") params.set("status", status);

      const res = (await apiClient.get(`/api/admin/bookings?${params.toString()}`)) as unknown as ApiResponse<
        PagedResult<AdminBookingItemDto>
      >;
      setItems(res.data?.items ?? []);
      setTotalCount(res.data?.totalCount ?? 0);
      setTotalPages(Math.max(1, res.data?.totalPages ?? 1));
    } catch {
      toast.error("Không thể tải danh sách đơn đặt sân.");
    } finally {
      setIsLoading(false);
    }
  }, [page, search, status]);

  React.useEffect(() => {
    const timer = setTimeout(() => {
      void fetchBookings();
    }, 250);
    return () => clearTimeout(timer);
  }, [fetchBookings]);

  const handleStatusChange = async (id: string, nextStatus: string) => {
    setUpdatingId(id);
    try {
      await apiClient.put(`/api/admin/bookings/${id}/status`, { status: nextStatus });
      toast.success("Cập nhật trạng thái đơn đặt sân thành công.");
      await fetchBookings();
    } catch {
      toast.error("Cập nhật trạng thái thất bại.");
    } finally {
      setUpdatingId(null);
    }
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Quản lý Đơn đặt sân</h1>
          <p className="text-muted-foreground text-sm">Tổng cộng {totalCount} đơn đặt sân trên hệ thống.</p>
        </div>
        <Button size="sm" variant="outline" onClick={() => void fetchBookings()} disabled={isLoading}>
          <RefreshCw className="mr-2 size-4" />
          Làm mới
        </Button>
      </div>

      <div className="flex flex-wrap items-center gap-3">
        <div className="relative w-full max-w-sm">
          <Search className="text-muted-foreground absolute top-2.5 left-2.5 size-4" />
          <Input
            placeholder="Tìm theo tên sân, khách đặt, SĐT, mã GD..."
            className="pl-8"
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPage(1);
            }}
          />
        </div>
        <Select
          value={status}
          onValueChange={(v) => {
            setStatus(v);
            setPage(1);
          }}
        >
          <SelectTrigger className="w-48">
            <SelectValue placeholder="Trạng thái" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="All">Tất cả trạng thái</SelectItem>
            <SelectItem value="PENDING">Chờ thanh toán</SelectItem>
            <SelectItem value="CONFIRMED">Đã xác nhận</SelectItem>
            <SelectItem value="COMPLETED">Hoàn thành</SelectItem>
            <SelectItem value="CANCELLED">Đã hủy</SelectItem>
          </SelectContent>
        </Select>
      </div>

      <div className="rounded-xl border bg-background">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Mã đơn</TableHead>
              <TableHead>Cơ sở / Sân</TableHead>
              <TableHead>Khách đặt</TableHead>
              <TableHead>Khung giờ</TableHead>
              <TableHead>Tổng tiền</TableHead>
              <TableHead>Trạng thái</TableHead>
              <TableHead className="text-right">Thao tác</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell colSpan={7} className="py-10 text-center text-muted-foreground">
                  Đang tải dữ liệu...
                </TableCell>
              </TableRow>
            ) : items.length === 0 ? (
              <TableRow>
                <TableCell colSpan={7} className="py-10 text-center text-muted-foreground">
                  Không có đơn đặt sân nào.
                </TableCell>
              </TableRow>
            ) : (
              items.map((b) => {
                const badge = STATUS_LABELS[b.status] ?? { label: b.status, className: "bg-slate-100 text-slate-700" };
                return (
                  <TableRow key={b.id}>
                    <TableCell className="font-mono text-xs">#{b.orderNumber || b.id.slice(0, 8)}</TableCell>
                    <TableCell>
                      <div className="font-medium">{b.venueName}</div>
                      <div className="text-muted-foreground text-xs">{b.courtName}</div>
                    </TableCell>
                    <TableCell>
                      <div className="font-medium">{b.bookerName}</div>
                      <div className="text-muted-foreground text-xs">{b.bookerPhone || "—"}</div>
                    </TableCell>
                    <TableCell className="text-xs">
                      <div>{formatDateTime(b.startTime)}</div>
                      <div className="text-muted-foreground">→ {formatDateTime(b.endTime)}</div>
                    </TableCell>
                    <TableCell className="font-medium">{formatVnd(b.totalPrice)}</TableCell>
                    <TableCell>
                      <Badge variant="secondary" className={badge.className}>
                        {badge.label}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-right">
                      <Select
                        value={b.status}
                        disabled={updatingId === b.id}
                        onValueChange={(next) => void handleStatusChange(b.id, next)}
                      >
                        <SelectTrigger className="ml-auto h-8 w-36 text-xs">
                          <SelectValue />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="PENDING">PENDING</SelectItem>
                          <SelectItem value="CONFIRMED">CONFIRMED</SelectItem>
                          <SelectItem value="COMPLETED">COMPLETED</SelectItem>
                          <SelectItem value="CANCELLED">CANCELLED</SelectItem>
                        </SelectContent>
                      </Select>
                    </TableCell>
                  </TableRow>
                );
              })
            )}
          </TableBody>
        </Table>
      </div>

      <div className="flex items-center justify-end gap-2">
        <span className="text-muted-foreground text-sm">
          Trang {page} / {totalPages}
        </span>
        <Button size="sm" variant="outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
          Trước
        </Button>
        <Button size="sm" variant="outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>
          Sau
        </Button>
      </div>
    </div>
  );
}
