import { type NextRequest, NextResponse } from "next/server";

import {
  ADMIN_REFRESH_COOKIE,
  ADMIN_TOKEN_COOKIE,
  getAdminCookieOptions,
  getAdminSessionFromToken,
  refreshAdminSession,
} from "@/lib/admin-auth";

const LOGIN_PATH = "/auth/v1/login";

function buildUpdatedCookieHeader(req: NextRequest, updates: Record<string, string>): string {
  const map = new Map<string, string>();
  for (const cookie of req.cookies.getAll()) {
    map.set(cookie.name, cookie.value);
  }
  for (const [k, v] of Object.entries(updates)) {
    map.set(k, v);
  }
  return Array.from(map.entries())
    .map(([k, v]) => `${k}=${v}`)
    .join("; ");
}

export async function proxy(req: NextRequest) {
  const { pathname } = req.nextUrl;
  const accessToken = req.cookies.get(ADMIN_TOKEN_COOKIE)?.value;
  const refreshToken = req.cookies.get(ADMIN_REFRESH_COOKIE)?.value;

  if (pathname.startsWith("/dashboard")) {
    const activeSession = getAdminSessionFromToken(accessToken, 5_000);
    if (activeSession) {
      return NextResponse.next();
    }

    if (accessToken && refreshToken) {
      const refreshed = await refreshAdminSession(accessToken, refreshToken);
      if (refreshed) {
        const requestHeaders = new Headers(req.headers);
        requestHeaders.set(
          "cookie",
          buildUpdatedCookieHeader(req, {
            [ADMIN_TOKEN_COOKIE]: refreshed.token,
            [ADMIN_REFRESH_COOKIE]: refreshed.refreshToken,
          }),
        );

        const response = NextResponse.next({
          request: { headers: requestHeaders },
        });
        response.cookies.set(ADMIN_TOKEN_COOKIE, refreshed.token, getAdminCookieOptions());
        response.cookies.set(ADMIN_REFRESH_COOKIE, refreshed.refreshToken, getAdminCookieOptions());
        return response;
      }
    }

    const loginRes = NextResponse.redirect(new URL(LOGIN_PATH, req.url));
    if (accessToken || refreshToken) {
      loginRes.cookies.set(ADMIN_TOKEN_COOKIE, "", getAdminCookieOptions(0));
      loginRes.cookies.set(ADMIN_REFRESH_COOKIE, "", getAdminCookieOptions(0));
    }
    return loginRes;
  }

  if (pathname === "/auth/v1/login" || pathname === "/auth/v2/login") {
    if (getAdminSessionFromToken(accessToken, 5_000)) {
      return NextResponse.redirect(new URL("/dashboard/default", req.url));
    }
  }

  return NextResponse.next();
}

export const config = {
  matcher: ["/dashboard/:path*", "/auth/:path*"],
};
