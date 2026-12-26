const rawApiOrigin = (import.meta.env.VITE_API_URL ?? '').trim().replace(/\/+$/, '');

/**
 * Base URL cho REST API của Frontend User.
 * - Local dev (không cấu hình VITE_API_URL): dùng '/api' đi qua Vite dev proxy.
 * - Production khác origin (cấu hình VITE_API_URL=https://api.domain.com): tự nối '/api' không trùng lặp.
 */
export const API_BASE_URL = rawApiOrigin
  ? rawApiOrigin.endsWith('/api')
    ? rawApiOrigin
    : `${rawApiOrigin}/api`
  : '/api';

const hubOrigin = rawApiOrigin.replace(/\/api$/i, '');

export function buildApiUrl(path: string): string {
  const normalizedPath = path.startsWith('/') ? path : `/${path}`;
  return `${API_BASE_URL}${normalizedPath}`;
}

export function buildHubUrl(hubPath: string): string {
  const normalizedPath = hubPath.startsWith('/') ? hubPath : `/${hubPath}`;
  return hubOrigin ? `${hubOrigin}${normalizedPath}` : normalizedPath;
}
