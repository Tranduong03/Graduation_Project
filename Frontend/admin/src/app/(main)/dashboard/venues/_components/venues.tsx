"use client";
"use no memo";

import * as React from "react";

import {
  Award,
  Building2,
  ChevronLeft,
  ChevronRight,
  Clock,
  Landmark,
  ListFilter,
  MapPin,
  Phone,
  Power,
  Search,
  ShieldAlert,
  Star,
  User,
} from "lucide-react";
import { toast } from "sonner";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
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
import { cn } from "@/lib/utils";
import type { AdminVenueDetailDto, AdminVenueListItemDto, ApiResponse, PagedResult } from "@/types/admin";

const STATUS_FILTER_OPTIONS = [
  { label: "Tất cả trạng thái", value: "All" },
  { label: "Đang hoạt động", value: "ACTIVE" },
  { label: "Tạm ngưng", value: "INACTIVE" },
  { label: "Chờ phê duyệt", value: "PENDING_APPROVAL" },
  { label: "Bị từ chối", value: "REJECTED" },
];

const PAGE_SIZE = 12;

function VenueStatusBadge({ status }: { readonly status: string }) {
  const normalized = status.toUpperCase();
  if (normalized === "ACTIVE") {
    return (
      <Badge
        variant="outline"
        className="border-emerald-500/20 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
      >
        Đang hoạt động
      </Badge>
    );
  }
  if (normalized === "INACTIVE") {
    return (
      <Badge variant="outline" className="border-destructive/20 bg-destructive/10 text-destructive">
        Tạm ngưng
      </Badge>
    );
  }
  if (normalized === "PENDING_APPROVAL") {
    return (
      <Badge variant="outline" className="border-amber-500/20 bg-amber-500/10 text-amber-600 dark:text-amber-400">
        Chờ duyệt
      </Badge>
    );
  }
  return <Badge variant="secondary">{status}</Badge>;
}

export function Venues() {
  const [venues, setVenues] = React.useState<AdminVenueListItemDto[]>([]);
  const [totalCount, setTotalCount] = React.useState(0);
  const [totalPages, setTotalPages] = React.useState(1);
  const [page, setPage] = React.useState(1);
  const [statusFilter, setStatusFilter] = React.useState("All");
  const [searchInput, setSearchInput] = React.useState("");
  const [appliedSearch, setAppliedSearch] = React.useState("");
  const [isLoading, setIsLoading] = React.useState(true);
  const [togglingId, setTogglingId] = React.useState<string | null>(null);

  const [detailData, setDetailData] = React.useState<AdminVenueDetailDto | null>(null);
  const [isDetailOpen, setIsDetailOpen] = React.useState(false);
  const [isDetailLoading, setIsDetailLoading] = React.useState(false);

  const fetchVenues = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams({
        page: String(page),
        pageSize: String(PAGE_SIZE),
      });
      if (statusFilter !== "All") {
        params.set("status", statusFilter);
      }
      if (appliedSearch) {
        params.set("search", appliedSearch);
      }

      const res = (await apiClient.get(`/api/admin/venues?${params.toString()}`)) as unknown as ApiResponse<
        PagedResult<AdminVenueListItemDto>
      >;

      if (res?.isSuccess && res.data) {
        setVenues(res.data.items ?? []);
        setTotalCount(res.data.totalCount ?? 0);
        setTotalPages(Math.max(res.data.totalPages ?? 1, 1));
      } else {
        setVenues([]);
      }
    } catch (err) {
      console.error("Failed to fetch admin venues:", err);
      toast.error("Không thể tải danh sách cơ sở sân.");
    } finally {
      setIsLoading(false);
    }
  }, [page, statusFilter, appliedSearch]);

  React.useEffect(() => {
    void fetchVenues();
  }, [fetchVenues]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    setAppliedSearch(searchInput.trim());
  };

  const handleToggleStatus = async (venue: AdminVenueListItemDto) => {
    const canToggle = venue.status === "ACTIVE" || venue.status === "INACTIVE";
    if (!canToggle) return;

    setTogglingId(venue.id);
    try {
      const res = (await apiClient.post(`/api/admin/venues/${venue.id}/toggle-status`)) as unknown as ApiResponse<{
        id: string;
        status: string;
      }>;

      if (res?.isSuccess && res.data) {
        const nextStatus = res.data.status;
        toast.success(res.message || "Đã cập nhật trạng thái cơ sở sân.");
        setDetailData((prev) => (prev && prev.id === venue.id ? { ...prev, status: nextStatus } : prev));
        await fetchVenues();
      } else {
        toast.error(res?.message || "Không thể thay đổi trạng thái sân.");
      }
    } catch (err) {
      console.error("Error toggling venue status:", err);
      toast.error("Lỗi khi thay đổi trạng thái cơ sở sân.");
    } finally {
      setTogglingId(null);
    }
  };

  const handleViewDetails = async (id: string) => {
    setIsDetailLoading(true);
    setIsDetailOpen(true);
    try {
      const res = (await apiClient.get(`/api/admin/venues/${id}`)) as unknown as ApiResponse<AdminVenueDetailDto>;
      if (res?.isSuccess && res.data) {
        setDetailData(res.data);
      } else {
        toast.error("Không thể tải chi tiết cơ sở.");
        setIsDetailOpen(false);
      }
    } catch (err) {
      console.error("Failed to fetch venue details:", err);
      toast.error("Lỗi khi tải chi tiết cơ sở sân.");
      setIsDetailOpen(false);
    } finally {
      setIsDetailLoading(false);
    }
  };

  const formatPrice = (price: number) => {
    return new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(price);
  };

  const getDayName = (day: number | null) => {
    if (day === null) return "Mọi ngày";
    if (day === 0) return "Chủ nhật";
    return `Thứ ${day + 1}`;
  };

  return (
    <div className="space-y-4">
      <Card>
        <CardHeader className="border-b has-data-[slot=card-action]:grid-cols-1 md:has-data-[slot=card-action]:grid-cols-[1fr_auto]">
          <div>
            <CardTitle className="text-xl leading-none">Cơ sở Sân Thể Thao</CardTitle>
            <CardDescription className="max-w-sm leading-snug">
              Quản lý toàn bộ cơ sở sân trên hệ thống, lọc theo trạng thái và bật/tắt hoạt động.
            </CardDescription>
          </div>
          <CardAction className="col-start-1 row-start-auto flex w-full flex-wrap justify-start gap-2 justify-self-stretch md:col-start-2 md:row-span-2 md:row-start-1 md:w-auto md:flex-nowrap md:justify-end md:justify-self-end">
            <form onSubmit={handleSearchSubmit} className="flex w-full gap-2 md:w-auto">
              <InputGroup className="h-7 w-full md:w-64">
                <InputGroupAddon align="inline-start">
                  <Search className="size-3.5" />
                </InputGroupAddon>
                <InputGroupInput
                  className="h-7"
                  placeholder="Tìm tên sân, địa chỉ, chủ sân..."
                  value={searchInput}
                  onChange={(e) => setSearchInput(e.target.value)}
                />
              </InputGroup>
              <Button type="submit" variant="default" size="sm">
                Tìm kiếm
              </Button>
            </form>
          </CardAction>
        </CardHeader>
        <CardContent className="flex flex-wrap items-center justify-between gap-3 px-4 py-3">
          <div className="flex items-center gap-3">
            <Select
              value={statusFilter}
              onValueChange={(val) => {
                setStatusFilter(val);
                setPage(1);
              }}
            >
              <SelectTrigger size="sm" className="w-[200px]">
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
          </div>

          <div className="text-muted-foreground text-sm tabular-nums">
            Tổng số cơ sở: <span className="font-semibold text-foreground">{totalCount}</span>
          </div>
        </CardContent>
      </Card>

      {isLoading ? (
        <div className="flex items-center justify-center py-20 text-muted-foreground">
          Đang tải danh sách cơ sở sân thể thao...
        </div>
      ) : venues.length === 0 ? (
        <div className="flex flex-col items-center justify-center space-y-2 rounded-lg border bg-card py-20 text-muted-foreground">
          <ShieldAlert className="size-8 text-muted-foreground/60" />
          <span>Không tìm thấy cơ sở sân nào khớp với bộ lọc hiện tại.</span>
        </div>
      ) : (
        <>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 md:grid-cols-3">
            {venues.map((venue) => {
              const canToggle = venue.status === "ACTIVE" || venue.status === "INACTIVE";
              const isToggling = togglingId === venue.id;

              return (
                <Card
                  key={venue.id}
                  className={cn(
                    "flex flex-col overflow-hidden border bg-card transition-all duration-300 hover:border-primary/30 hover:shadow-md",
                    venue.status === "INACTIVE" && "opacity-80",
                  )}
                >
                  <div className="group relative flex aspect-video w-full items-center justify-center overflow-hidden border-b bg-muted/60">
                    {venue.avatarUrl ? (
                      <img
                        src={venue.avatarUrl}
                        alt={venue.name}
                        className="size-full object-cover transition-transform duration-500 group-hover:scale-105"
                      />
                    ) : (
                      <Building2 className="size-12 text-muted-foreground/30" />
                    )}

                    <div className="absolute top-2 left-2 rounded bg-background/90 backdrop-blur-sm">
                      <VenueStatusBadge status={venue.status} />
                    </div>

                    {venue.averageRating > 0 && (
                      <div className="absolute top-2 right-2 flex items-center gap-1 rounded bg-black/60 px-2 py-0.5 font-semibold text-xs text-yellow-400 shadow backdrop-blur-sm">
                        <Star className="size-3 fill-current" />
                        <span>{venue.averageRating.toFixed(1)}</span>
                        <span className="font-normal text-white/60">({venue.reviewCount})</span>
                      </div>
                    )}
                  </div>

                  <CardContent className="flex flex-1 flex-col justify-between space-y-4 p-4">
                    <div className="space-y-2">
                      <div className="space-y-1">
                        <h3 className="line-clamp-1 font-semibold text-base text-foreground leading-tight">
                          {venue.name}
                        </h3>
                        <p className="flex items-start gap-1 text-muted-foreground text-xs">
                          <MapPin className="mt-0.5 size-3 shrink-0" />
                          <span className="line-clamp-2">{venue.address}</span>
                        </p>
                        <p className="flex items-center gap-1 text-muted-foreground text-xs">
                          <User className="size-3 shrink-0" />
                          <span className="truncate">
                            Chủ sân: <strong className="text-foreground">{venue.ownerName || "—"}</strong>
                          </span>
                        </p>
                      </div>

                      <div className="flex flex-wrap gap-1">
                        {venue.sportTypes?.map((sport) => (
                          <Badge key={sport} variant="secondary" className="px-1.5 py-0 font-medium text-[10px]">
                            {sport}
                          </Badge>
                        ))}
                      </div>
                    </div>

                    <div className="flex items-center justify-between border-t pt-2 text-muted-foreground text-xs">
                      <div className="flex items-center gap-1">
                        <Clock className="size-3.5" />
                        <span>
                          {venue.operatingStartHour.substring(0, 5)} - {venue.operatingEndHour.substring(0, 5)}
                        </span>
                      </div>
                      <div>
                        Sân con:{" "}
                        <span className="font-semibold text-foreground">
                          {venue.courtCount} / {venue.venueScale}
                        </span>
                      </div>
                    </div>

                    <div className="flex items-center justify-between gap-2 pt-1">
                      <div className="text-xs">
                        <div className="text-muted-foreground">Giá chỉ từ</div>
                        <div className="font-bold text-primary text-sm">
                          {formatPrice(venue.minPrice)}
                          <span className="font-normal text-[10px] text-muted-foreground">/h</span>
                        </div>
                      </div>
                      <div className="flex items-center gap-1.5">
                        {canToggle && (
                          <Button
                            size="sm"
                            variant={venue.status === "ACTIVE" ? "destructive" : "default"}
                            disabled={isToggling}
                            onClick={() => void handleToggleStatus(venue)}
                          >
                            <Power className="size-3.5" />
                            {venue.status === "ACTIVE" ? "Tạm ngưng" : "Kích hoạt"}
                          </Button>
                        )}
                        <Button size="sm" variant="outline" onClick={() => void handleViewDetails(venue.id)}>
                          Chi tiết
                        </Button>
                      </div>
                    </div>
                  </CardContent>
                </Card>
              );
            })}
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

      <Dialog open={isDetailOpen} onOpenChange={setIsDetailOpen}>
        <DialogContent className="max-h-[85vh] max-w-3xl overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="text-lg">Chi tiết Cơ sở Sân Thể Thao</DialogTitle>
            <DialogDescription>
              Xem thông tin chủ sở hữu, danh sách sân nhỏ, cấu hình bảng giá và trạng thái vận hành.
            </DialogDescription>
          </DialogHeader>

          {isDetailLoading || !detailData ? (
            <div className="flex flex-col items-center justify-center space-y-2 py-10 text-muted-foreground">
              <span className="size-6 animate-spin rounded-full border-2 border-primary border-t-transparent" />
              <span>Đang tải thông tin chi tiết cơ sở...</span>
            </div>
          ) : (
            <div className="space-y-6">
              <div className="grid grid-cols-1 gap-4 rounded-lg border bg-muted/30 p-4 md:grid-cols-2">
                <div className="space-y-2">
                  <div className="flex flex-wrap items-center gap-2">
                    <h2 className="font-bold text-foreground text-xl">{detailData.name}</h2>
                    <VenueStatusBadge status={detailData.status} />
                  </div>
                  <p className="flex items-start gap-1 text-muted-foreground text-sm">
                    <MapPin className="mt-0.5 size-4 shrink-0" />
                    <span>{detailData.address}</span>
                  </p>
                  <p className="flex items-center gap-1 text-muted-foreground text-xs">
                    <User className="size-3.5" /> Chủ sân:{" "}
                    <strong className="text-foreground">{detailData.ownerName}</strong> ({detailData.ownerEmail})
                  </p>
                  <div className="flex flex-wrap items-center gap-4 pt-1 text-xs">
                    <span className="flex items-center gap-1 text-muted-foreground">
                      <Phone className="size-3.5" /> Hotline:{" "}
                      <strong className="text-foreground">{detailData.contactPhone || "Chưa cập nhật"}</strong>
                    </span>
                    <span className="flex items-center gap-1 text-muted-foreground">
                      <Clock className="size-3.5" /> Hoạt động:{" "}
                      <strong className="text-foreground">
                        {detailData.operatingStartHour.substring(0, 5)} - {detailData.operatingEndHour.substring(0, 5)}
                      </strong>
                    </span>
                  </div>
                </div>

                <div className="flex flex-col justify-center gap-2 border-t pt-3 md:items-end md:border-t-0 md:border-l md:pt-0 md:pl-4">
                  <div className="flex items-center gap-1.5">
                    <Award className="size-4 text-yellow-500" />
                    <span className="font-semibold text-sm">Đánh giá trung bình:</span>
                    <span className="rounded bg-yellow-500/10 px-2 py-0.5 font-bold text-sm text-yellow-600 dark:text-yellow-400">
                      {detailData.averageRating > 0 ? `${detailData.averageRating.toFixed(1)} / 5.0` : "Chưa có"}
                    </span>
                  </div>
                  <div className="text-muted-foreground text-xs">
                    ({detailData.reviewCount} lượt đánh giá từ khách hàng)
                  </div>
                </div>
              </div>

              {detailData.galleryImages && detailData.galleryImages.length > 0 && (
                <div className="space-y-2">
                  <h4 className="font-semibold text-foreground/80 text-sm">
                    Thư viện ảnh ({detailData.galleryImages.length})
                  </h4>
                  <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
                    {detailData.galleryImages.map((imgUrl, idx) => (
                      <div key={imgUrl} className="aspect-video overflow-hidden rounded-lg border bg-muted">
                        <img
                          src={imgUrl}
                          alt={`Minh họa sân ${idx + 1}`}
                          className="size-full object-cover transition duration-300 hover:scale-105"
                        />
                      </div>
                    ))}
                  </div>
                </div>
              )}

              {detailData.description && (
                <div className="space-y-1.5">
                  <h4 className="font-semibold text-foreground/80 text-sm">Giới thiệu</h4>
                  <div className="whitespace-pre-wrap rounded-lg border bg-card p-3 text-muted-foreground text-sm leading-relaxed">
                    {detailData.description}
                  </div>
                </div>
              )}

              <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
                <div className="space-y-3">
                  <h4 className="flex items-center gap-1.5 font-semibold text-foreground/80 text-sm">
                    <Building2 className="size-4 text-primary" /> Danh sách sân ({detailData.courts.length})
                  </h4>
                  <div className="max-h-[250px] divide-y overflow-y-auto rounded-lg border bg-card">
                    {detailData.courts.length === 0 ? (
                      <div className="p-4 text-center text-muted-foreground text-xs italic">Chưa cấu hình sân nhỏ</div>
                    ) : (
                      detailData.courts.map((court) => (
                        <div key={court.id} className="flex items-center justify-between p-3 text-sm">
                          <div>
                            <span className="font-medium text-foreground">{court.courtName}</span>
                            {court.sportType ? (
                              <span className="ml-2 text-muted-foreground text-xs">({court.sportType})</span>
                            ) : null}
                          </div>
                          <Badge
                            variant="outline"
                            className={
                              court.status === "AVAILABLE"
                                ? "border-emerald-500/20 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
                                : "border-amber-500/20 bg-amber-500/10 text-amber-600 dark:text-amber-400"
                            }
                          >
                            {court.status === "AVAILABLE" ? "Sẵn sàng" : "Bận / Bảo trì"}
                          </Badge>
                        </div>
                      ))
                    )}
                  </div>
                </div>

                <div className="space-y-3">
                  <h4 className="flex items-center gap-1.5 font-semibold text-foreground/80 text-sm">
                    <Landmark className="size-4 text-primary" /> Khung giờ & Bảng giá
                  </h4>
                  <div className="max-h-[250px] divide-y overflow-y-auto rounded-lg border bg-card">
                    {detailData.priceRules.length === 0 ? (
                      <div className="p-4 text-center text-muted-foreground text-xs italic">Chưa cấu hình bảng giá</div>
                    ) : (
                      detailData.priceRules.map((rule) => (
                        <div
                          key={`${rule.dayOfWeek ?? "all"}-${rule.startHour}-${rule.endHour}-${rule.sportType}`}
                          className="flex items-center justify-between p-3 text-sm"
                        >
                          <div className="space-y-0.5">
                            <span className="font-medium text-foreground">{getDayName(rule.dayOfWeek)}</span>
                            <div className="flex items-center gap-1 text-muted-foreground text-xs">
                              <Clock className="size-3" />
                              <span>
                                {rule.startHour.substring(0, 5)} - {rule.endHour.substring(0, 5)}
                              </span>
                            </div>
                          </div>
                          <span className="font-semibold text-primary">
                            {formatPrice(rule.price)}
                            <span className="font-normal text-[10px] text-muted-foreground">/h</span>
                          </span>
                        </div>
                      ))
                    )}
                  </div>
                </div>
              </div>

              <DialogFooter className="flex justify-end gap-2 border-t pt-4">
                {(detailData.status === "ACTIVE" || detailData.status === "INACTIVE") && (
                  <Button
                    variant={detailData.status === "ACTIVE" ? "destructive" : "default"}
                    disabled={togglingId === detailData.id}
                    onClick={() => void handleToggleStatus(detailData)}
                  >
                    <Power className="size-4" />
                    {detailData.status === "ACTIVE" ? "Tạm ngưng cơ sở này" : "Kích hoạt lại cơ sở"}
                  </Button>
                )}
                <Button variant="outline" onClick={() => setIsDetailOpen(false)}>
                  Đóng
                </Button>
              </DialogFooter>
            </div>
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}
