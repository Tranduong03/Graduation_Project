export const ADMIN_TOKEN_COOKIE = "adminToken";
export const ADMIN_REFRESH_COOKIE = "adminRefreshToken";
export const ADMIN_COOKIE_MAX_AGE_SECONDS = 60 * 60 * 24 * 7;

export interface AdminSessionUser {
  id: string;
  username: string;
  email: string;
  name: string;
  avatar: string;
  role: string;
  roles: string[];
}

export function getBackendBaseUrl(): string {
  const raw = process.env.API_URL ?? process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5001";
  return raw.replace(/\/+$/, "");
}

export function getAdminCookieOptions(maxAge = ADMIN_COOKIE_MAX_AGE_SECONDS) {
  return {
    httpOnly: true,
    sameSite: "lax" as const,
    path: "/",
    secure: process.env.NODE_ENV === "production",
    maxAge,
  };
}

function decodeJwtPayload(token: string): Record<string, unknown> | null {
  try {
    const parts = token.split(".");
    if (parts.length !== 3 || !parts[1]) return null;

    const base64 = parts[1].replace(/-/g, "+").replace(/_/g, "/");
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), "=");
    const binary = atob(padded);
    const bytes = Uint8Array.from(binary, (c) => c.charCodeAt(0));
    return JSON.parse(new TextDecoder().decode(bytes)) as Record<string, unknown>;
  } catch {
    return null;
  }
}

export function getAdminSessionFromToken(token: string | undefined, skewMs = 0): AdminSessionUser | null {
  if (!token) return null;

  const payload = decodeJwtPayload(token);
  if (!payload) return null;

  if (typeof payload.exp !== "number" || payload.exp * 1000 <= Date.now() + skewMs) {
    return null;
  }

  const rawRoles = payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] ?? payload.role;
  const roles = Array.isArray(rawRoles)
    ? rawRoles.filter((r): r is string => typeof r === "string")
    : typeof rawRoles === "string"
      ? [rawRoles]
      : [];

  if (!roles.some((r) => r === "Admin")) {
    return null;
  }

  const id = typeof payload.sub === "string" ? payload.sub : "";
  const username = typeof payload.unique_name === "string" ? payload.unique_name : "admin";
  const email = typeof payload.email === "string" ? payload.email : "";
  const fullName = typeof payload.FullName === "string" && payload.FullName.trim() ? payload.FullName : username;
  const avatar = typeof payload.AvatarUrl === "string" ? payload.AvatarUrl : "";

  return {
    id,
    username,
    email,
    name: fullName,
    avatar,
    role: "Admin",
    roles,
  };
}

export async function refreshAdminSession(
  accessToken: string,
  refreshToken: string,
): Promise<{ token: string; refreshToken: string; user: AdminSessionUser } | null> {
  try {
    const response = await fetch(`${getBackendBaseUrl()}/api/auth/refresh`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ accessToken, refreshToken }),
      cache: "no-store",
    });

    if (!response.ok) return null;

    const data = (await response.json()) as Record<string, unknown>;
    const newAccessToken = (data.token ?? data.Token) as string | undefined;
    const newRefreshToken = (data.refreshToken ?? data.RefreshToken) as string | undefined;
    if (!newAccessToken || !newRefreshToken) return null;

    const session = getAdminSessionFromToken(newAccessToken);
    if (!session) return null;

    return {
      token: newAccessToken,
      refreshToken: newRefreshToken,
      user: session,
    };
  } catch {
    return null;
  }
}
