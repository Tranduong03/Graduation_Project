import { type NextRequest, NextResponse } from "next/server";

import {
  ADMIN_REFRESH_COOKIE,
  ADMIN_TOKEN_COOKIE,
  getAdminCookieOptions,
  getBackendBaseUrl,
  refreshAdminSession,
} from "@/lib/admin-auth";

const ALLOWED_PREFIXES = ["api/admin", "api/sport-categories", "api/public"];

function isAllowedPath(segments: string[]): string | null {
  if (segments.length === 0 || segments.some((s) => !s || s === "." || s === "..")) {
    return null;
  }
  const joined = segments.join("/");
  const isAllowed = ALLOWED_PREFIXES.some((prefix) => joined === prefix || joined.startsWith(`${prefix}/`));
  return isAllowed ? joined : null;
}

async function handleProxy(req: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params;
  const targetPath = isAllowedPath(path);
  if (!targetPath) {
    return NextResponse.json({ isSuccess: false, message: "Đường dẫn API không hợp lệ." }, { status: 400 });
  }

  const accessToken = req.cookies.get(ADMIN_TOKEN_COOKIE)?.value;
  const refreshToken = req.cookies.get(ADMIN_REFRESH_COOKIE)?.value;

  if (!accessToken) {
    return NextResponse.json({ isSuccess: false, message: "Chưa đăng nhập." }, { status: 401 });
  }

  const targetUrl = `${getBackendBaseUrl()}/${targetPath}${req.nextUrl.search}`;
  const rawBody = req.method === "GET" || req.method === "HEAD" ? undefined : await req.text();

  const forward = async (token: string) => {
    const headers = new Headers();
    const contentType = req.headers.get("content-type");
    if (contentType) headers.set("Content-Type", contentType);
    const acceptLanguage = req.headers.get("accept-language");
    if (acceptLanguage) headers.set("Accept-Language", acceptLanguage);
    headers.set("Authorization", `Bearer ${token}`);

    return fetch(targetUrl, {
      method: req.method,
      headers,
      body: rawBody,
      cache: "no-store",
    });
  };

  let backendRes = await forward(accessToken);
  let rotatedTokens: { token: string; refreshToken: string } | null = null;
  let shouldClearCookies = false;

  if (backendRes.status === 401 && refreshToken) {
    const refreshed = await refreshAdminSession(accessToken, refreshToken);
    if (refreshed) {
      rotatedTokens = { token: refreshed.token, refreshToken: refreshed.refreshToken };
      backendRes = await forward(refreshed.token);
    } else {
      shouldClearCookies = true;
    }
  }

  const resText = await backendRes.text();
  const outHeaders = new Headers();
  const resContentType = backendRes.headers.get("content-type");
  if (resContentType) outHeaders.set("Content-Type", resContentType);

  const response = new NextResponse(resText || null, {
    status: backendRes.status,
    headers: outHeaders,
  });

  if (rotatedTokens) {
    response.cookies.set(ADMIN_TOKEN_COOKIE, rotatedTokens.token, getAdminCookieOptions());
    response.cookies.set(ADMIN_REFRESH_COOKIE, rotatedTokens.refreshToken, getAdminCookieOptions());
  } else if (shouldClearCookies || backendRes.status === 401) {
    response.cookies.set(ADMIN_TOKEN_COOKIE, "", getAdminCookieOptions(0));
    response.cookies.set(ADMIN_REFRESH_COOKIE, "", getAdminCookieOptions(0));
  }

  return response;
}

export const GET = handleProxy;
export const POST = handleProxy;
export const PUT = handleProxy;
export const PATCH = handleProxy;
export const DELETE = handleProxy;
