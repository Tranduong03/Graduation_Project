import axiosClient from '../api/axiosClient';
import type { ApiMessageResponse } from '../types/api';
import type {
  AuthTokenResponse,
  ChangePasswordRequest,
  ForgotPasswordRequest,
  LoginRequest,
  RegisterRequest,
  ResetPasswordRequest,
} from '../types/auth';

export const authService = {
  login: (data: LoginRequest): Promise<AuthTokenResponse> => {
    return axiosClient.post('/auth/login', data) as unknown as Promise<AuthTokenResponse>;
  },

  register: (data: RegisterRequest): Promise<AuthTokenResponse> => {
    return axiosClient.post('/auth/register', data) as unknown as Promise<AuthTokenResponse>;
  },

  googleLogin: (token: string): Promise<AuthTokenResponse> => {
    return axiosClient.post('/auth/google-login', { token }) as unknown as Promise<AuthTokenResponse>;
  },

  forgotPassword: (data: ForgotPasswordRequest): Promise<ApiMessageResponse> => {
    return axiosClient.post('/auth/forgot-password', data) as unknown as Promise<ApiMessageResponse>;
  },

  resetPassword: (data: ResetPasswordRequest): Promise<ApiMessageResponse> => {
    return axiosClient.post('/auth/reset-password', data) as unknown as Promise<ApiMessageResponse>;
  },

  changePassword: (data: ChangePasswordRequest): Promise<ApiMessageResponse> => {
    return axiosClient.put('/auth/change-password', data) as unknown as Promise<ApiMessageResponse>;
  },

  logout: (tokens?: { accessToken?: string | null; refreshToken?: string | null }): Promise<ApiMessageResponse> => {
    return axiosClient.post('/auth/logout', tokens ?? {}) as unknown as Promise<ApiMessageResponse>;
  },
};
