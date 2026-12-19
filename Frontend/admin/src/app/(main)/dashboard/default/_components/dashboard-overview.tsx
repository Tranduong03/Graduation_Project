"use client";

import * as React from "react";

import { toast } from "sonner";

import apiClient from "@/lib/api-client";
import type { AdminDashboardStatsDto, ApiResponse } from "@/types/admin";

import { MetricCards } from "./metric-cards";
import { PerformanceOverview } from "./performance-overview";
import { SubscriberOverview } from "./subscriber-overview";

const EMPTY_STATS: AdminDashboardStatsDto = {
  totalUsers: 0,
  activeUsers: 0,
  lockedUsers: 0,
  newUsersLast30Days: 0,
  totalVenues: 0,
  activeVenues: 0,
  inactiveVenues: 0,
  pendingVenues: 0,
  pendingOwnerRequests: 0,
  totalBookings: 0,
  confirmedBookings: 0,
  todayBookings: 0,
  totalRevenue: 0,
  totalMatches: 0,
  openMatches: 0,
  activeTeams: 0,
  last7Days: [],
  recentUsers: [],
};

export function DashboardOverview() {
  const [stats, setStats] = React.useState<AdminDashboardStatsDto>(EMPTY_STATS);
  const [isLoading, setIsLoading] = React.useState(true);

  const fetchStats = React.useCallback(async () => {
    setIsLoading(true);
    try {
      const res = (await apiClient.get("/api/admin/stats")) as unknown as ApiResponse<AdminDashboardStatsDto>;
      if (res?.isSuccess && res.data) {
        setStats(res.data);
      }
    } catch (err) {
      console.error("Failed to fetch admin dashboard stats:", err);
      toast.error("Không thể tải số liệu thống kê tổng quan.");
    } finally {
      setIsLoading(false);
    }
  }, []);

  React.useEffect(() => {
    void fetchStats();
  }, [fetchStats]);

  if (isLoading) {
    return (
      <div className="flex items-center justify-center py-24 text-muted-foreground">
        Đang tải số liệu tổng quan hệ thống...
      </div>
    );
  }

  return (
    <div className="@container/main flex flex-col gap-4 md:gap-6">
      <MetricCards stats={stats} />
      <PerformanceOverview data={stats.last7Days} />
      <SubscriberOverview users={stats.recentUsers} totalUsers={stats.totalUsers} />
    </div>
  );
}
