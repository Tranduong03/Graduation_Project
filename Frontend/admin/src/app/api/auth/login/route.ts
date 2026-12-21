import { NextResponse } from "next/server";

import {
  ADMIN_REFRESH_COOKIE,
  ADMIN_TOKEN_COOKIE,
  getAdminCookieOptions,
  getAdminSessionFromToken,
  getBackendBaseUrl,
} from "@/lib/admin-auth";

export async function POST(req: Request) {
  try {
    const body = (await req.json()) as { username?: string; usernameOrEmail?: string; password?: string };
    const usernameOrEmail = (body.usernameOrEmail ?? body.username ?? "").trim();
    const password = body.password ?? "";

    if (!usernameOrEmail || !password) {
      return NextResponse.json(
        { isSuccess: false, message: "Vui lòng nhập đầy đủ tài khoản và mật khẩu." },
        { status: 400 },
      );
    }

    const backendRes = await fetch(`${getBackendBaseUrl()}/api/auth/admin-login`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        usernameOrEmail,
        password,
      }),
      cache: "no-store",
    });

    const data = (await backendRes.json().catch(() => null)) as Record<string, unknown> | null;
    if (!backendRes.ok || !data) {
      return NextResponse.json(
        { isSuccess: false, message: (data?.message as string | undefined) ?? "Đăng nhập thất bại." },
        { status: backendRes.status || 401 },
      );
    }

    const token = (data.token ?? data.Token) as string | undefined;
    const refreshToken = (data.refreshToken ?? data.RefreshToken) as string | undefined;
    const session = getAdminSessionFromToken(token);

    if (!token || !refreshToken || !session) {
      return NextResponse.json(
        { isSuccess: false, message: "Tài khoản không có quyền truy cập trang quản trị." },
        { status: 403 },
      );
    }

    const res = NextResponse.json({ isSuccess: true, user: session });
    res.cookies.set(ADMIN_TOKEN_COOKIE, token, getAdminCookieOptions());
    res.cookies.set(ADMIN_REFRESH_COOKIE, refreshToken, getAdminCookieOptions());
    return res;
  } catch {
    return NextResponse.json({ isSuccess: false, message: "Không thể kết nối máy chủ xác thực." }, { status: 502 });
  }
}
