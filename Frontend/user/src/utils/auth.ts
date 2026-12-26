import axios from 'axios';
import { buildApiUrl } from '../api/apiConfig';
import { ASPNET_NAMEID_CLAIM, type AuthTokenResponse } from '../types/auth';
import {
  clearAuthTokens,
  decodeToken,
  getAccessToken,
  getRefreshToken,
  setAuthTokens,
} from './authSession';

// Singleton promise to hold the ongoing refresh token request
let refreshPromise: Promise<string | null> | null = null;

export async function refreshAccessToken(): Promise<string | null> {
  if (refreshPromise) {
    return refreshPromise;
  }

  const token = getAccessToken();
  const refreshToken = getRefreshToken();

  if (!token || !refreshToken) {
    clearAuthTokens();
    return null;
  }

  refreshPromise = (async () => {
    try {
      const res = await axios.post<AuthTokenResponse>(buildApiUrl('/auth/refresh'), {
        accessToken: token,
        refreshToken,
      });

      const newAccessToken = res.data.token || res.data.Token;
      const newRefreshToken = res.data.refreshToken || res.data.RefreshToken;

      if (newAccessToken && newRefreshToken) {
        setAuthTokens(newAccessToken, newRefreshToken);
        return newAccessToken;
      }
      throw new Error('Response body does not contain valid access or refresh tokens.');
    } catch (err) {
      console.error('Failed to automatically refresh expired token:', err);
      clearAuthTokens();
      return null;
    } finally {
      refreshPromise = null;
    }
  })();

  return refreshPromise;
}

export async function ensureValidToken(): Promise<string | null> {
  const token = getAccessToken();
  if (!token) return null;

  const decoded = decodeToken(token);
  if (!decoded || typeof decoded.exp !== 'number') {
    clearAuthTokens();
    return null;
  }

  const expTime = decoded.exp * 1000;
  // If token is still valid for more than 30 seconds, return it
  if (expTime - Date.now() > 30000) {
    return token;
  }

  // If token is expired/close to expiry, refresh it
  return await refreshAccessToken();
}

export function getCurrentUserId(): string | null {
  const token = getAccessToken();
  if (!token) return null;

  const decoded = decodeToken(token);
  if (!decoded) return null;

  return decoded.sub || decoded.nameid || decoded[ASPNET_NAMEID_CLAIM] || null;
}

export async function logoutSession(): Promise<void> {
  const accessToken = getAccessToken();
  const refreshToken = getRefreshToken();

  try {
    if (accessToken || refreshToken) {
      await axios.post(
        buildApiUrl('/auth/logout'),
        {
          accessToken: accessToken ?? '',
          refreshToken: refreshToken ?? '',
        },
        accessToken
          ? {
              headers: {
                Authorization: `Bearer ${accessToken}`,
              },
            }
          : undefined,
      );
    }
  } catch (err) {
    console.warn('Server logout warning:', err);
  } finally {
    clearAuthTokens();
  }
}
