"use client";

import Link from "next/link";

import { format, parseISO } from "date-fns";
import { ArrowRight } from "lucide-react";

import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { cn, getInitials } from "@/lib/utils";
import type { UserListItem } from "@/types/admin";

const ROLE_LABELS: Record<string, string> = {
  Admin: "Quản trị viên",
  Owner: "Chủ sân",
  Staff: "Nhân viên",
  Default: "Người chơi",
};

function formatJoinDate(value: string): string {
  try {
    return format(parseISO(value), "dd/MM/yyyy");
  } catch {
    return value;
  }
}

export function SubscriberOverview({
  users,
  totalUsers,
}: {
  readonly users: ReadonlyArray<UserListItem>;
  readonly totalUsers: number;
}) {
  return (
    <Card>
      <CardHeader>
        <CardTitle className="leading-none">Người dùng mới đăng ký ({totalUsers} tổng cộng)</CardTitle>
        <CardDescription>Danh sách tài khoản vừa gia nhập hệ thống SportConnect gần đây.</CardDescription>
        <CardAction>
          <Button asChild variant="outline" size="sm">
            <Link prefetch={false} href="/dashboard/users">
              Quản lý tất cả
              <ArrowRight className="size-3.5" />
            </Link>
          </Button>
        </CardAction>
      </CardHeader>

      <CardContent className="pt-0">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Người dùng</TableHead>
              <TableHead>Vai trò</TableHead>
              <TableHead>Điểm uy tín</TableHead>
              <TableHead>Trạng thái</TableHead>
              <TableHead className="text-right">Ngày tham gia</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {users.length === 0 ? (
              <TableRow>
                <TableCell colSpan={5} className="h-24 text-center text-muted-foreground">
                  Chưa có người dùng nào.
                </TableCell>
              </TableRow>
            ) : (
              users.map((u) => {
                const displayName = u.fullName || u.username;
                return (
                  <TableRow key={u.id}>
                    <TableCell>
                      <div className="flex items-center gap-3">
                        <Avatar className="size-8 bg-muted font-medium">
                          {u.avatarUrl ? <AvatarImage src={u.avatarUrl} alt={displayName} /> : null}
                          <AvatarFallback>{getInitials(displayName)}</AvatarFallback>
                        </Avatar>
                        <div className="min-w-0">
                          <div className="truncate font-medium text-sm">{displayName}</div>
                          <div className="truncate text-muted-foreground text-xs">{u.email}</div>
                        </div>
                      </div>
                    </TableCell>
                    <TableCell>
                      <div className="flex flex-wrap gap-1">
                        {(u.roles ?? []).map((role) => (
                          <Badge key={role} variant="secondary" className="text-xs">
                            {ROLE_LABELS[role] ?? role}
                          </Badge>
                        ))}
                      </div>
                    </TableCell>
                    <TableCell>
                      <Badge variant="outline" className="font-mono">
                        {Math.round(u.trustScore)} / 100
                      </Badge>
                    </TableCell>
                    <TableCell>
                      <Badge
                        variant="outline"
                        className={cn(
                          "gap-1.5 border px-2 py-0.5 font-medium",
                          u.status
                            ? "border-emerald-500/20 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
                            : "border-destructive/20 bg-destructive/10 text-destructive",
                        )}
                      >
                        <span className={cn("size-1.5 rounded-full", u.status ? "bg-emerald-500" : "bg-destructive")} />
                        {u.status ? "Hoạt động" : "Bị khóa"}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-right text-sm">{formatJoinDate(u.createdAt)}</TableCell>
                  </TableRow>
                );
              })
            )}
          </TableBody>
        </Table>
      </CardContent>
    </Card>
  );
}
