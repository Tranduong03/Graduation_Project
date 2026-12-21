"use client";

import * as React from "react";
import { RefreshCw, Search, Trash2 } from "lucide-react";
import { toast } from "sonner";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import apiClient from "@/lib/api-client";
import type { AdminTeamItemDto, ApiResponse, PagedResult } from "@/types/admin";

export function AdminTeams() {
  const [items, setItems] = React.useState<AdminTeamItemDto[]>([]);
  const [totalCount, setTotalCount] = React.useState(0);
  const [page, setPage] = React.useState(1);
  const [totalPages, setTotalPages] = React.useState(1);
  const [search, setSearch] = React.useState("");
  const [isLoading, setIsLoading] = React.useState(true);

  const fetchTeams = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams({ page: String(page), pageSize: "20" });
      if (search.trim()) params.set("search", search.trim());

      const res = (await apiClient.get(`/api/admin/teams?${params.toString()}`)) as unknown as ApiResponse<
        PagedResult<AdminTeamItemDto>
      >;
      setItems(res.data?.items ?? []);
      setTotalCount(res.data?.totalCount ?? 0);
      setTotalPages(Math.max(1, res.data?.totalPages ?? 1));
    } catch {
      toast.error("Không thể tải danh sách đội nhóm.");
    } finally {
      setIsLoading(false);
    }
  }, [page, search]);

  React.useEffect(() => {
    const timer = setTimeout(() => void fetchTeams(), 250);
    return () => clearTimeout(timer);
  }, [fetchTeams]);

  const handleDelete = async (id: string, name: string) => {
    if (!window.confirm(`Xóa vĩnh viễn đội "${name}"?`)) return;
    try {
      await apiClient.delete(`/api/admin/teams/${id}`);
      toast.success("Đã xóa đội nhóm.");
      await fetchTeams();
    } catch {
      toast.error("Xóa đội nhóm thất bại.");
    }
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Quản lý Đội nhóm / CLB</h1>
          <p className="text-muted-foreground text-sm">Tổng cộng {totalCount} đội nhóm.</p>
        </div>
        <Button size="sm" variant="outline" onClick={() => void fetchTeams()} disabled={isLoading}>
          <RefreshCw className="mr-2 size-4" />
          Làm mới
        </Button>
      </div>

      <div className="relative w-full max-w-sm">
        <Search className="text-muted-foreground absolute top-2.5 left-2.5 size-4" />
        <Input
          placeholder="Tìm theo tên đội, khu vực, đội trưởng..."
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
              <TableHead>Tên đội</TableHead>
              <TableHead>Môn / Trình độ</TableHead>
              <TableHead>Đội trưởng</TableHead>
              <TableHead>Thành viên</TableHead>
              <TableHead>Khu vực</TableHead>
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
                  Không có đội nhóm nào.
                </TableCell>
              </TableRow>
            ) : (
              items.map((t) => (
                <TableRow key={t.id}>
                  <TableCell className="font-medium">{t.name}</TableCell>
                  <TableCell>
                    <Badge variant="secondary">{t.sportType || "—"}</Badge>
                    {t.skillLevel && <span className="text-muted-foreground ml-2 text-xs">{t.skillLevel}</span>}
                  </TableCell>
                  <TableCell>{t.creatorName}</TableCell>
                  <TableCell>{t.memberCount}</TableCell>
                  <TableCell className="text-sm">{t.location || "—"}</TableCell>
                  <TableCell className="text-right">
                    <Button size="sm" variant="destructive" onClick={() => void handleDelete(t.id, t.name)}>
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
