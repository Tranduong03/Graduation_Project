import { NextResponse } from "next/server";

import { ADMIN_REFRESH_COOKIE, ADMIN_TOKEN_COOKIE, getAdminCookieOptions } from "@/lib/admin-auth";

export async function POST() {
  const res = NextResponse.json({ isSuccess: true });
  res.cookies.set(ADMIN_TOKEN_COOKIE, "", getAdminCookieOptions(0));
  res.cookies.set(ADMIN_REFRESH_COOKIE, "", getAdminCookieOptions(0));
  return res;
}
