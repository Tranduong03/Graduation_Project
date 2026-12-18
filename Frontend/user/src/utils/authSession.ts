import { jwtDecode } from 'jwt-decode';
import { ASPNET_ROLE_CLAIM, type JwtPayload } from '../types/auth';

const ACCESS_TOKEN_KEY = 'token';
const REFRESH_TOKEN_KEY = 'refreshToken';

export const AUTH_CHANGED_EVENT = 'auth-changed';

export function getAccessToken(): string | null {
  return localStorage.getItem(ACCESS_TOKEN_KEY);
}

export function getRefreshToken(): string | null {
  return localStorage.getItem(REFRESH_TOKEN_KEY);
}

export function hasRefreshToken(): boolean {
  return Boolean(getRefreshToken());
}

export function dispatchAuthChanged(): void {
  window.dispatchEvent(new Event(AUTH_CHANGED_EVENT));
}

export function setAuthTokens(token: string, refreshToken?: string | null): void {
  localStorage.setItem(ACCESS_TOKEN_KEY, token);
  if (refreshToken) {
    localStorage.setItem(REFRESH_TOKEN_KEY, refreshToken);
  }
  dispatchAuthChanged();
}

export function clearAuthTokens(): void {
  localStorage.removeItem(ACCESS_TOKEN_KEY);
  localStorage.removeItem(REFRESH_TOKEN_KEY);
  dispatchAuthChanged();
}

export function decodeToken(token: string): JwtPayload | null {
  try {
    return jwtDecode<JwtPayload>(token);
  } catch {
    return null;
  }
}

export function getUserRoles(decoded: JwtPayload | null): string[] {
  if (!decoded) return [];
  const rawRole = decoded[ASPNET_ROLE_CLAIM] ?? decoded.role;
  if (Array.isArray(rawRole)) {
    return rawRole.filter((role): role is string => typeof role === 'string');
  }
  return typeof rawRole === 'string' && rawRole.length > 0 ? [rawRole] : [];
}

export function hasAnyRole(roles: string[], allowedRoles: string[]): boolean {
  const normalizedAllowed = allowedRoles.map((role) => role.toLowerCase());
  return roles.some((role) => normalizedAllowed.includes(role.toLowerCase()));
}
