"use client";
"use no memo";

import * as React from "react";

import {
  type ColumnFiltersState,
  getCoreRowModel,
  getFilteredRowModel,
  getSortedRowModel,
  type PaginationState,
  type SortingState,
  useReactTable,
  type VisibilityState,
} from "@tanstack/react-table";
import { Search } from "lucide-react";
import { toast } from "sonner";

import { DataTable } from "@/components/data-table";
import { Button } from "@/components/ui/button";
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group";
import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import apiClient from "@/lib/api-client";
import type { ApiResponse, PagedResult, RoleDto, UserListItem } from "@/types/admin";

import { usersColumns } from "./users-columns";

const roleFilterOptions = [
  { label: "Tất cả vai trò", value: "All" },
  { label: "Quản trị viên", value: "Admin" },
  { label: "Chủ sân", value: "Owner" },
  { label: "Nhân viên", value: "Staff" },
  { label: "Người chơi", value: "Default" },
];

const statusFilterOptions = [
  { label: "Tất cả trạng thái", value: "All" },
  { label: "Hoạt động", value: "active" },
  { label: "Bị khóa", value: "locked" },
];

const ROLE_MODAL_LABELS: Record<string, string> = {
  Default: "Người chơi (Default)",
  Staff: "Nhân viên (Staff)",
  Owner: "Chủ sân (Owner)",
  Admin: "Quản trị viên (Admin)",
};

const ROLE_MODAL_DESCS: Record<string, string> = {
  Default: "Môn sinh, người chơi đặt sân cơ bản",
  Staff: "Nhân viên hỗ trợ quản lý vận hành",
  Owner: "Quản lý cơ sở thể thao, cấu hình sân, lịch đặt",
  Admin: "Quyền tối cao quản lý toàn hệ thống",
};

export function Users() {
  const [users, setUsers] = React.useState<UserListItem[]>([]);
  const [totalCount, setTotalCount] = React.useState(0);
  const [totalPages, setTotalPages] = React.useState(1);
  const [isLoading, setIsLoading] = React.useState(true);
  const [searchInput, setSearchInput] = React.useState("");
  const [debouncedSearch, setDebouncedSearch] = React.useState("");

  const [rowSelection, setRowSelection] = React.useState({});
  const [sorting, setSorting] = React.useState<SortingState>([{ id: "createdAt", desc: true }]);
  const [columnFilters, setColumnFilters] = React.useState<ColumnFiltersState>([]);
  const [columnVisibility, setColumnVisibility] = React.useState<VisibilityState>({
    search: false,
  });
  const [pagination, setPagination] = React.useState<PaginationState>({
    pageIndex: 0,
    pageSize: 20,
  });
  const [availableRoles, setAvailableRoles] = React.useState<RoleDto[]>([]);

  React.useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(searchInput.trim());
      setPagination((prev) => (prev.pageIndex === 0 ? prev : { ...prev, pageIndex: 0 }));
    }, 300);
    return () => clearTimeout(timer);
  }, [searchInput]);

  const fetchUsers = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams({
        page: String(pagination.pageIndex + 1),
        pageSize: String(pagination.pageSize),
      });
      if (debouncedSearch) {
        params.set("search", debouncedSearch);
      }
      const res = (await apiClient.get(`/api/admin/users?${params.toString()}`)) as unknown as ApiResponse<
        PagedResult<UserListItem>
      >;
      if (res?.isSuccess && res.data) {
        setUsers(res.data.items ?? []);
        setTotalCount(res.data.totalCount ?? 0);
        setTotalPages(Math.max(res.data.totalPages ?? 1, 1));
      }
    } catch (err) {
      console.error("Failed to fetch users:", err);
      toast.error("Không thể tải danh sách người dùng.");
    } finally {
      setIsLoading(false);
    }
  }, [pagination.pageIndex, pagination.pageSize, debouncedSearch]);

  const fetchAvailableRoles = React.useCallback(async () => {
    try {
      const res = (await apiClient.get("/api/admin/roles")) as unknown as ApiResponse<RoleDto[]>;
      if (res?.isSuccess && res.data) {
        setAvailableRoles(res.data ?? []);
      }
    } catch (err) {
      console.error("Failed to fetch available roles:", err);
    }
  }, []);

  React.useEffect(() => {
    void fetchUsers();
  }, [fetchUsers]);

  React.useEffect(() => {
    void fetchAvailableRoles();
  }, [fetchAvailableRoles]);

  const [isRolesModalOpen, setIsRolesModalOpen] = React.useState(false);
  const [selectedUser, setSelectedUser] = React.useState<UserListItem | null>(null);
  const [selectedRoles, setSelectedRoles] = React.useState<string[]>([]);
  const [isSavingRoles, setIsSavingRoles] = React.useState(false);

  const handleEditRoles = (user: UserListItem) => {
    setSelectedUser(user);
    setSelectedRoles(user.roles || []);
    setIsRolesModalOpen(true);
  };

  const handleSaveRoles = async () => {
    if (!selectedUser) return;
    setIsSavingRoles(true);
    try {
      const res = (await apiClient.put(`/api/admin/users/${selectedUser.id}/roles`, {
        roles: selectedRoles,
      })) as unknown as ApiResponse<null>;
      if (res?.isSuccess) {
        toast.success("Cập nhật phân quyền người dùng thành công!");
        setIsRolesModalOpen(false);
        void fetchUsers();
      } else {
        toast.error(res?.message || "Không thể cập nhật phân quyền.");
      }
    } catch (err) {
      console.error("Error updating user roles:", err);
      toast.error("Lỗi khi cập nhật vai trò người dùng.");
    } finally {
      setIsSavingRoles(false);
    }
  };

  const handleRoleCheckboxChange = (role: string, checked: boolean) => {
    if (checked) {
      setSelectedRoles((prev) => [...prev, role]);
    } else {
      setSelectedRoles((prev) => prev.filter((r) => r !== role));
    }
  };

  const handleToggleStatus = async (userId: string) => {
    try {
      const res = (await apiClient.post(`/api/admin/users/${userId}/toggle-status`)) as unknown as ApiResponse<null>;
      if (res?.isSuccess) {
        toast.success("Cập nhật trạng thái tài khoản thành công!");
        void fetchUsers();
      } else {
        toast.error("Không thể cập nhật trạng thái.");
      }
    } catch (err) {
      console.error("Error toggling user status:", err);
      toast.error("Lỗi khi cập nhật trạng thái tài khoản.");
    }
  };

  const table = useReactTable({
    data: users,
    columns: usersColumns,
    pageCount: totalPages,
    manualPagination: true,
    state: {
      rowSelection,
      sorting,
      columnFilters,
      columnVisibility,
      pagination,
    },
    meta: {
      onToggleStatus: handleToggleStatus,
      onEditRoles: handleEditRoles,
    },
    getRowId: (row) => row.id,
    autoResetPageIndex: false,
    enableRowSelection: true,
    onRowSelectionChange: setRowSelection,
    onSortingChange: setSorting,
    onColumnFiltersChange: setColumnFilters,
    onColumnVisibilityChange: setColumnVisibility,
    onPaginationChange: setPagination,
    getCoreRowModel: getCoreRowModel(),
    getFilteredRowModel: getFilteredRowModel(),
    getSortedRowModel: getSortedRowModel(),
  });

  const roleFilterValue = (table.getColumn("roles")?.getFilterValue() as string) ?? "All";
  const statusFilterValue = (table.getColumn("status")?.getFilterValue() as string) ?? "All";
  const selectedCount = table.getFilteredSelectedRowModel().rows.length;

  function setColumnSelectFilter(columnId: string, value: string) {
    if (value === "All") {
      table.getColumn(columnId)?.setFilterValue(undefined);
    } else {
      table.getColumn(columnId)?.setFilterValue(value);
    }
  }

  return (
    <Card>
      <CardHeader className="border-b has-data-[slot=card-action]:grid-cols-1 md:has-data-[slot=card-action]:grid-cols-[1fr_auto]">
        <CardTitle className="text-xl leading-none">Người dùng</CardTitle>
        <CardDescription className="max-w-sm leading-snug">
          Quản lý người dùng, vai trò và trạng thái tài khoản trên hệ thống.
        </CardDescription>
        <CardAction className="col-start-1 row-start-auto flex w-full flex-wrap justify-start gap-2 justify-self-stretch md:col-start-2 md:row-span-2 md:row-start-1 md:w-auto md:flex-nowrap md:justify-end md:justify-self-end">
          <InputGroup className="h-7 w-full md:w-64">
            <InputGroupAddon align="inline-start">
              <Search className="size-3.5" />
            </InputGroupAddon>
            <InputGroupInput
              className="h-7"
              placeholder="Tìm tên, username, email..."
              value={searchInput}
              onChange={(event) => setSearchInput(event.target.value)}
            />
          </InputGroup>
        </CardAction>
      </CardHeader>
      <CardContent className="flex flex-col gap-4 px-0">
        <div className="flex flex-wrap items-center justify-between gap-3 px-4">
          <div className="flex flex-wrap items-center gap-3">
            <Select value={roleFilterValue} onValueChange={(value) => setColumnSelectFilter("roles", value)}>
              <SelectTrigger size="sm">
                <span className="text-muted-foreground">Vai trò:</span>
                <SelectValue />
              </SelectTrigger>
              <SelectContent position="popper" align="start">
                <SelectGroup>
                  {roleFilterOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>

            <Select value={statusFilterValue} onValueChange={(value) => setColumnSelectFilter("status", value)}>
              <SelectTrigger size="sm">
                <span className="text-muted-foreground">Trạng thái:</span>
                <SelectValue />
              </SelectTrigger>
              <SelectContent position="popper" align="start">
                <SelectGroup>
                  {statusFilterOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </div>

          <div className="text-muted-foreground text-sm tabular-nums">
            {selectedCount > 0 ? `Đã chọn ${selectedCount} / ` : ""}Tổng {totalCount} người dùng
          </div>
        </div>

        {isLoading ? (
          <div className="flex items-center justify-center py-20 text-muted-foreground">
            Đang tải danh sách người dùng...
          </div>
        ) : (
          <DataTable table={table} id="users-rows-per-page" emptyMessage="Không tìm thấy người dùng nào." />
        )}
      </CardContent>

      {/* Role Assignment Dialog */}
      <Dialog open={isRolesModalOpen} onOpenChange={setIsRolesModalOpen}>
        <DialogContent className="sm:max-w-[425px]">
          <DialogHeader>
            <DialogTitle>Phân quyền vai trò</DialogTitle>
            <DialogDescription>
              Thiết lập các vai trò hệ thống cho tài khoản người dùng:{" "}
              <strong className="text-foreground">{selectedUser?.fullName || selectedUser?.username}</strong>
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-4 py-4">
            <div className="flex flex-col gap-3">
              {availableRoles.map((role) => {
                const checked = selectedRoles.includes(role.roleName);
                const isDisabled = role.roleName === "Default";
                const label = ROLE_MODAL_LABELS[role.roleName] || role.roleName;
                const desc = role.description || ROLE_MODAL_DESCS[role.roleName] || "Vai trò hệ thống";

                return (
                  <div
                    key={role.roleName}
                    className="flex items-start gap-3 rounded-lg border p-3 transition-colors hover:bg-muted/50"
                  >
                    <Checkbox
                      id={`role-${role.roleName}`}
                      checked={checked}
                      disabled={isDisabled}
                      onCheckedChange={(val) => handleRoleCheckboxChange(role.roleName, !!val)}
                      className="mt-1"
                    />
                    <div className="grid gap-0.5 leading-none">
                      <label
                        htmlFor={`role-${role.roleName}`}
                        className="cursor-pointer font-semibold text-foreground text-sm leading-none peer-disabled:cursor-not-allowed peer-disabled:opacity-75"
                      >
                        {label}
                      </label>
                      <p className="mt-1 text-muted-foreground text-xs">{desc}</p>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setIsRolesModalOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleSaveRoles} disabled={isSavingRoles}>
              {isSavingRoles ? "Đang lưu..." : "Xác nhận"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </Card>
  );
}
