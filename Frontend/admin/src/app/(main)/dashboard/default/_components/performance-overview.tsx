"use client";

import { format, parseISO } from "date-fns";
import { Bar, CartesianGrid, ComposedChart, Line, XAxis, YAxis } from "recharts";

import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import {
  type ChartConfig,
  ChartContainer,
  ChartLegend,
  ChartLegendContent,
  ChartTooltip,
  ChartTooltipContent,
} from "@/components/ui/chart";
import type { AdminDailyStatDto } from "@/types/admin";

const chartConfig = {
  revenue: {
    label: "Doanh thu (VNĐ)",
    color: "var(--chart-1)",
  },
  bookingsCount: {
    label: "Lượt đặt sân",
    color: "var(--chart-2)",
  },
  newUsersCount: {
    label: "Người dùng mới",
    color: "var(--chart-3)",
  },
} satisfies ChartConfig;

function formatShortDate(dateStr: string): string {
  try {
    return format(parseISO(dateStr), "dd/MM");
  } catch {
    return dateStr;
  }
}

export function PerformanceOverview({ data }: { readonly data: ReadonlyArray<AdminDailyStatDto> }) {
  const chartData = data.map((d) => ({
    ...d,
    label: formatShortDate(d.date),
  }));

  return (
    <Card>
      <CardHeader>
        <CardTitle>Hoạt động 7 ngày gần nhất</CardTitle>
        <CardDescription>
          Thống kê doanh thu xác nhận, số lượt đặt sân và tài khoản đăng ký mới theo múi giờ Việt Nam (UTC+7).
        </CardDescription>
      </CardHeader>
      <CardContent>
        <ChartContainer config={chartConfig} className="aspect-auto h-[280px] w-full">
          <ComposedChart data={chartData} margin={{ left: 8, right: 8, top: 10, bottom: 0 }}>
            <CartesianGrid vertical={false} />
            <XAxis dataKey="label" tickLine={false} axisLine={false} tickMargin={8} />
            <YAxis yAxisId="left" tickLine={false} axisLine={false} width={40} allowDecimals={false} />
            <YAxis
              yAxisId="right"
              orientation="right"
              tickLine={false}
              axisLine={false}
              width={72}
              tickFormatter={(v: number) => (v >= 1000 ? `${Math.round(v / 1000)}k` : `${v}`)}
            />
            <ChartTooltip content={<ChartTooltipContent />} />
            <ChartLegend content={<ChartLegendContent />} />
            <Bar
              yAxisId="left"
              dataKey="bookingsCount"
              fill="var(--color-bookingsCount)"
              radius={[6, 6, 0, 0]}
              maxBarSize={36}
            />
            <Bar
              yAxisId="left"
              dataKey="newUsersCount"
              fill="var(--color-newUsersCount)"
              radius={[6, 6, 0, 0]}
              maxBarSize={36}
            />
            <Line
              yAxisId="right"
              type="monotone"
              dataKey="revenue"
              stroke="var(--color-revenue)"
              strokeWidth={2.5}
              dot={{ r: 3 }}
            />
          </ComposedChart>
        </ChartContainer>
      </CardContent>
    </Card>
  );
}
