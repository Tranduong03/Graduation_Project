"use client";

import { Building2, CalendarCheck2, CircleDollarSign, Users } from "lucide-react";

import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import type { AdminDashboardStatsDto } from "@/types/admin";

function formatVnd(amount: number): string {
  return new Intl.NumberFormat("vi-VN", {
    style: "currency",
    currency: "VND",
    maximumFractionDigits: 0,
  }).format(amount);
}

export function MetricCards({ stats }: { readonly stats: AdminDashboardStatsDto }) {
  return (
    <div className="grid grid-cols-1 gap-4 *:data-[slot=card]:bg-linear-to-t *:data-[slot=card]:from-primary/5 *:data-[slot=card]:to-card *:data-[slot=card]:shadow-xs xl:grid-cols-4 dark:*:data-[slot=card]:bg-card">
      <Card>
        <CardHeader>
          <CardTitle>
            <div className="flex size-7 items-center justify-center rounded-lg border bg-muted text-muted-foreground">
              <CircleDollarSign className="size-4" />
            </div>
          </CardTitle>
          <CardDescription>Tổng doanh thu đặt sân</CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-1">
          <div className="flex flex-wrap items-center gap-2">
            <div className="font-medium text-2xl tabular-nums leading-none tracking-tight">
              {formatVnd(stats.totalRevenue)}
            </div>
            <Badge variant="secondary">{stats.confirmedBookings} đơn hoàn tất</Badge>
          </div>
          <p className="text-muted-foreground text-sm">Tổng {stats.totalBookings} lượt đặt sân trên toàn hệ thống</p>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>
            <div className="flex size-7 items-center justify-center rounded-lg border bg-muted text-muted-foreground">
              <Users className="size-4" />
            </div>
          </CardTitle>
          <CardDescription>Người dùng hệ thống</CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-1">
          <div className="flex flex-wrap items-center gap-2">
            <div className="font-medium text-3xl tabular-nums leading-none tracking-tight">{stats.totalUsers}</div>
            <Badge>+{stats.newUsersLast30Days} (30 ngày)</Badge>
          </div>
          <p className="text-muted-foreground text-sm">
            {stats.activeUsers} đang hoạt động · {stats.lockedUsers} bị khóa
          </p>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>
            <div className="flex size-7 items-center justify-center rounded-lg border bg-muted text-muted-foreground">
              <Building2 className="size-4" />
            </div>
          </CardTitle>
          <CardDescription>Cơ sở sân thể thao</CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-1">
          <div className="flex flex-wrap items-center gap-2">
            <div className="font-medium text-3xl tabular-nums leading-none tracking-tight">
              {stats.activeVenues} / {stats.totalVenues}
            </div>
            {stats.pendingOwnerRequests > 0 ? (
              <Badge variant="destructive">{stats.pendingOwnerRequests} chờ duyệt Owner</Badge>
            ) : (
              <Badge variant="outline">0 chờ duyệt</Badge>
            )}
          </div>
          <p className="text-muted-foreground text-sm">
            {stats.inactiveVenues} tạm ngưng · {stats.pendingVenues} chờ kích hoạt
          </p>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>
            <div className="flex size-7 items-center justify-center rounded-lg border bg-muted text-muted-foreground">
              <CalendarCheck2 className="size-4" />
            </div>
          </CardTitle>
          <CardDescription>Lịch hôm nay & Cộng đồng</CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-1">
          <div className="flex flex-wrap items-center gap-2">
            <div className="font-medium text-3xl tabular-nums leading-none tracking-tight">{stats.todayBookings}</div>
            <Badge variant="secondary">Lịch đặt hôm nay</Badge>
          </div>
          <p className="text-muted-foreground text-sm">
            {stats.openMatches} / {stats.totalMatches} kèo đang mở · {stats.activeTeams} CLB
          </p>
        </CardContent>
      </Card>
    </div>
  );
}
