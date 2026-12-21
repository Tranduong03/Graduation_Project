"use client";

import * as React from "react";
import { RefreshCw, Search, Star, Trash2 } from "lucide-react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import apiClient from "@/lib/api-client";
import type { AdminReviewItemDto, ApiResponse, PagedResult } from "@/types/admin";

export function AdminReviews() {
  const [items, setItems] = React.useState<AdminReviewItemDto[]>([]);
  const [totalCount, setTotalCount] = React.useState(0);
  const [page, setPage] = React.useState(1);
  const [totalPages, setTotalPages] = React.useState(1);
  const [search, setSearch] = React.useState("");
  const [isLoading, setIsLoading] = React.useState(true);

  const fetchReviews = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams({ page: String(page), pageSize: "20" });
      if (search.trim()) params.set("search", search.trim());

      const res = (await apiClient.get(`/api/admin/reviews?${params.toString()}`)) as unknown as ApiResponse<
        PagedResult<AdminReviewItemDto>
      >;
      setItems(res.data?.items ?? []);
      setTotalCount(res.data?.totalCount ?? 0);
      setTotalPages(Math.max(1, res.data?.totalPages ?? 1));
    } catch {
      toast.error("Không thể tải danh sách đánh giá.");
    } finally {
      setIsLoading(false);
    }
  }, [page, search]);

  React.useEffect(() => {
    const timer = setTimeout(() => void fetchReviews(), 250);
    return () => clearTimeout(timer);
  }, [fetchReviews]);

  const handleDelete = async (id: string) => {
    if (!window.confirm("Xóa đánh giá này? Điểm trung bình của sân sẽ được tính lại.")) return;
    try {
      await apiClient.delete(`/api/admin/reviews/${id}`);
      toast.success("Đã xóa đánh giá.");
      await fetchReviews();
    } catch {
      toast.error("Xóa đánh giá thất bại.");
    }
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Kiểm duyệt Đánh giá</h1>
          <p className="text-muted-foreground text-sm">Tổng cộng {totalCount} đánh giá.</p>
        </div>
        <Button size="sm" variant="outline" onClick={() => void fetchReviews()} disabled={isLoading}>
          <RefreshCw className="mr-2 size-4" />
          Làm mới
        </Button>
      </div>

      <div className="relative w-full max-w-sm">
        <Search className="text-muted-foreground absolute top-2.5 left-2.5 size-4" />
        <Input
          placeholder="Tìm theo sân, người đánh giá, nội dung..."
          className="pl-8"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value);
            setPage(1);
          }}
        />
      </div>

      <div className="rounded-xl border bg-background">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Cơ sở sân</TableHead>
              <TableHead>Người đánh giá</TableHead>
              <TableHead>Số sao</TableHead>
              <TableHead>Nội dung</TableHead>
              <TableHead>Ngày tạo</TableHead>
              <TableHead className="text-right">Thao tác</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell colSpan={6} className="py-10 text-center text-muted-foreground">
                  Đang tải dữ liệu...
                </TableCell>
              </TableRow>
            ) : items.length === 0 ? (
              <TableRow>
                <TableCell colSpan={6} className="py-10 text-center text-muted-foreground">
                  Không có đánh giá nào.
                </TableCell>
              </TableRow>
            ) : (
              items.map((r) => (
                <TableRow key={r.id}>
                  <TableCell className="font-medium">{r.venueName}</TableCell>
                  <TableCell>{r.userName}</TableCell>
                  <TableCell>
                    <span className="inline-flex items-center gap-1 font-medium text-amber-600">
                      <Star className="size-3.5 fill-amber-500 text-amber-500" />
                      {r.rating}/5
                    </span>
                  </TableCell>
                  <TableCell className="max-w-md truncate text-sm">{r.comment || "—"}</TableCell>
                  <TableCell className="text-xs text-muted-foreground">
                    {new Date(r.createdAt).toLocaleDateString("vi-VN")}
                  </TableCell>
                  <TableCell className="text-right">
                    <Button size="sm" variant="destructive" onClick={() => void handleDelete(r.id)}>
                      <Trash2 className="mr-1 size-3.5" />
                      Xóa
                    </Button>
                  </TableCell>
                </TableRow>
              ))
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
