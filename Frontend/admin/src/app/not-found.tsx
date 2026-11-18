"use client";

import Link from "next/link";
import { AlertCircle, ArrowLeft } from "lucide-react";
import { Button } from "@/components/ui/button";

export default function NotFound() {
  return (
    <div className="flex min-h-dvh flex-col items-center justify-center p-6 bg-muted/40 text-center">
      <div className="w-full max-w-md p-8 rounded-xl border bg-card text-card-foreground shadow-lg transition-all duration-300 hover:shadow-xl">
        <div className="mx-auto mb-6 flex h-16 w-16 items-center justify-center rounded-full bg-destructive/10 text-destructive">
          <AlertCircle className="h-10 w-10" />
        </div>
        
        <h1 className="text-3xl font-bold tracking-tight text-foreground mb-3">
          404 - Không tìm thấy trang
        </h1>
        
        <p className="text-muted-foreground text-sm leading-relaxed mb-8">
          Rất tiếc! Trang bạn đang tìm kiếm không tồn tại hoặc đã bị di chuyển sang một địa chỉ khác.
        </p>

        <div className="flex flex-col sm:flex-row gap-3 justify-center">
          <Button asChild variant="default" className="w-full sm:w-auto">
            <Link prefetch={false} replace href="/dashboard/default">
              <ArrowLeft className="mr-2 h-4 w-4" />
              Quay lại Dashboard
            </Link>
          </Button>
        </div>
      </div>
    </div>
  );
}
