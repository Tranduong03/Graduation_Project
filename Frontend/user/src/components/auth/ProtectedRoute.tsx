import { useEffect, useState } from 'react';
import { Navigate, Outlet } from 'react-router-dom';
import {
  clearAuthTokens,
  decodeToken,
  getAccessToken,
  getUserRoles,
  hasAnyRole,
  hasRefreshToken,
} from '../../utils/authSession';

interface ProtectedRouteProps {
  allowedRoles?: string[];
  unauthorizedRedirect?: string;
}

type GuardStatus = 'ok' | 'unauthenticated' | 'invalid' | 'unauthorized';

function evaluateGuardStatus(
  allowedRoles: string[] | undefined,
  nowMs: number
): GuardStatus {
  const token = getAccessToken();
  if (!token) {
    return 'unauthenticated';
  }

  const decoded = decodeToken(token);
  if (!decoded || typeof decoded.exp !== 'number') {
    return 'invalid';
  }

  if (decoded.exp * 1000 < nowMs && !hasRefreshToken()) {
    return 'invalid';
  }

  if (allowedRoles && allowedRoles.length > 0) {
    const roles = getUserRoles(decoded);
    if (!hasAnyRole(roles, allowedRoles)) {
      return 'unauthorized';
    }
  }

  return 'ok';
}

export default function ProtectedRoute({
  allowedRoles,
  unauthorizedRedirect = '/',
}: ProtectedRouteProps) {
  const [checkTime] = useState(() => Date.now());
  const status = evaluateGuardStatus(allowedRoles, checkTime);

  useEffect(() => {
    if (status === 'invalid') {
      clearAuthTokens();
    }
  }, [status]);

  if (status === 'unauthenticated' || status === 'invalid') {
    return <Navigate to="/login" replace />;
  }

  if (status === 'unauthorized') {
    return <Navigate to={unauthorizedRedirect} replace />;
  }

  return <Outlet />;
}
