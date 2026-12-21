"use client";

import * as React from "react";
import { Ban, RefreshCw, Search } from "lucide-react";
import { toast } from "sonner";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import apiClient from "@/lib/api-client";
import type { AdminMatchItemDto, ApiResponse, PagedResult } from "@/types/admin";

export function AdminMatches() {
  const [items, setItems] = React.useState<AdminMatchItemDto[]>([]);
  const [totalCount, setTotalCount] = React.useState(0);
  const [page, setPage] = React.useState(1);
  const [totalPages, setTotalPages] = React.useState(1);
  const [search, setSearch] = React.useState("");
  const [status, setStatus] = React.useState("All");
  const [isLoading, setIsLoading] = React.useState(true);

  const fetchMatches = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams({ page: String(page), pageSize: "20" });
      if (search.trim()) params.set("search", search.trim());
      if (status !== "All") params.set("status", status);

      const res = (await apiClient.get(`/api/admin/matches?${params.toString()}`)) as unknown as ApiResponse<
        PagedResult<AdminMatchItemDto>
      >;
      setItems(res.data?.items ?? []);
      setTotalCount(res.data?.totalCount ?? 0);
      setTotalPages(Math.max(1, res.data?.totalPages ?? 1));
    } catch {
      toast.error("Không thể tải danh sách kèo đấu.");
    } finally {
      setIsLoading(false);
    }
  }, [page, search, status]);

  React.useEffect(() => {
    const timer = setTimeout(() => void fetchMatches(), 250);
    return () => clearTimeout(timer);
  }, [fetchMatches]);

  const handleCancel = async (id: string, title: string) => {
    if (!window.confirm(`Bạn chắc chắn muốn hủy kèo "${title}"?`)) return;
    try {
      await apiClient.delete(`/api/admin/matches/${id}`);
      toast.success("Đã hủy kèo đấu.");
      await fetchMatches();
    } catch {
      toast.error("Hủy kèo đấu thất bại.");
    }
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Quản lý Kèo đấu</h1>
          <p className="text-muted-foreground text-sm">Tổng cộng {totalCount} kèo đấu.</p>
        </div>
        <Button size="sm" variant="outline" onClick={() => void fetchMatches()} disabled={isLoading}>
          <RefreshCw className="mr-2 size-4" />
          Làm mới
        </Button>
      </div>

      <div className="flex flex-wrap items-center gap-3">
        <div className="relative w-full max-w-sm">
          <Search className="text-muted-foreground absolute top-2.5 left-2.5 size-4" />
          <Input
            placeholder="Tìm theo tiêu đề, host, sân..."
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
          <SelectTrigger className="w-44">
            <SelectValue placeholder="Trạng thái" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="All">Tất cả</SelectItem>
            <SelectItem value="OPEN">Đang mở (OPEN)</SelectItem>
            <SelectItem value="FULL">Đã đủ (FULL)</SelectItem>
            <SelectItem value="COMPLETED">Hoàn tất</SelectItem>
            <SelectItem value="CANCELLED">Đã hủy</SelectItem>
          </SelectContent>
        </Select>
      </div>

      <div className="rounded-xl border bg-background">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Kèo đấu</TableHead>
              <TableHead>Host</TableHead>
              <TableHead>Sân</TableHead>
              <TableHead>Người chơi</TableHead>
              <TableHead>Trạng thái</TableHead>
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
                  Không có kèo đấu nào.
                </TableCell>
              </TableRow>
            ) : (
              items.map((m) => (
                <TableRow key={m.id}>
                  <TableCell>
                    <div className="font-medium">{m.title}</div>
                    <div className="text-muted-foreground text-xs">{m.sportType || "—"}</div>
                  </TableCell>
                  <TableCell>{m.hostName}</TableCell>
                  <TableCell className="text-sm">{m.venueName}</TableCell>
                  <TableCell>
                    {m.currentPlayers} / {m.maxPlayers}
                  </TableCell>
                  <TableCell>
                    <Badge variant="outline">{m.status}</Badge>
                  </TableCell>
                  <TableCell className="text-right">
                    {m.status !== "CANCELLED" && (
                      <Button
                        size="sm"
                        variant="destructive"
                        onClick={() => void handleCancel(m.id, m.title)}
                      >
                        <Ban className="mr-1 size-3.5" />
                        Hủy kèo
                      </Button>
                    )}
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
