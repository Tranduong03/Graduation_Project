import { type NextRequest, NextResponse } from "next/server";

import { ADMIN_REFRESH_COOKIE, ADMIN_TOKEN_COOKIE, getAdminCookieOptions, getBackendBaseUrl } from "@/lib/admin-auth";

export async function POST(req: NextRequest) {
  const accessToken = req.cookies.get(ADMIN_TOKEN_COOKIE)?.value;
  const refreshToken = req.cookies.get(ADMIN_REFRESH_COOKIE)?.value;

  if (accessToken || refreshToken) {
    try {
      const headers: Record<string, string> = {
        "Content-Type": "application/json",
      };
      if (accessToken) {
        headers.Authorization = `Bearer ${accessToken}`;
      }

      await fetch(`${getBackendBaseUrl()}/api/auth/logout`, {
        method: "POST",
        headers,
        body: JSON.stringify({
          accessToken: accessToken ?? "",
          refreshToken: refreshToken ?? "",
        }),
        cache: "no-store",
      });
    } catch {
      // Clear local HttpOnly cookies even if backend is unreachable
    }
  }

  const res = NextResponse.json({ isSuccess: true });
  res.cookies.set(ADMIN_TOKEN_COOKIE, "", getAdminCookieOptions(0));
  res.cookies.set(ADMIN_REFRESH_COOKIE, "", getAdminCookieOptions(0));
  return res;
}
