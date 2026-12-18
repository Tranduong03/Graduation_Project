export const ASPNET_ROLE_CLAIM =
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
export const ASPNET_NAMEID_CLAIM =
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';

export interface JwtPayload {
  sub?: string;
  id?: string;
  nameid?: string;
  email?: string;
  unique_name?: string;
  FullName?: string;
  AvatarUrl?: string;
  exp?: number;
  role?: string | string[];
  [ASPNET_ROLE_CLAIM]?: string | string[];
  [ASPNET_NAMEID_CLAIM]?: string;
}

export interface TokenResponse {
  token: string;
  refreshToken: string;
}

export interface AuthTokenResponse {
  token?: string;
  refreshToken?: string;
  Token?: string;
  RefreshToken?: string;
  message?: string;
  Message?: string;
}

export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email?: string | null;
  password: string;
  fullName: string;
  phone?: string | null;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  email: string;
  otp: string;
  newPassword: string;
}

export interface ChangePasswordRequest {
  oldPassword: string;
  newPassword: string;
}
