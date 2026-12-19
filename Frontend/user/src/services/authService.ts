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
    return axiosClient.post('/Auth/login', data) as unknown as Promise<AuthTokenResponse>;
  },

  register: (data: RegisterRequest): Promise<AuthTokenResponse> => {
    return axiosClient.post('/Auth/register', data) as unknown as Promise<AuthTokenResponse>;
  },

  googleLogin: (token: string): Promise<AuthTokenResponse> => {
    return axiosClient.post('/Auth/google-login', { token }) as unknown as Promise<AuthTokenResponse>;
  },

  forgotPassword: (data: ForgotPasswordRequest): Promise<ApiMessageResponse> => {
    return axiosClient.post('/Auth/forgot-password', data) as unknown as Promise<ApiMessageResponse>;
  },

  resetPassword: (data: ResetPasswordRequest): Promise<ApiMessageResponse> => {
    return axiosClient.post('/Auth/reset-password', data) as unknown as Promise<ApiMessageResponse>;
  },

  changePassword: (data: ChangePasswordRequest): Promise<ApiMessageResponse> => {
    return axiosClient.put('/Auth/change-password', data) as unknown as Promise<ApiMessageResponse>;
  },

  logout: (tokens?: { accessToken?: string | null; refreshToken?: string | null }): Promise<ApiMessageResponse> => {
    return axiosClient.post('/Auth/logout', tokens ?? {}) as unknown as Promise<ApiMessageResponse>;
  },
};
