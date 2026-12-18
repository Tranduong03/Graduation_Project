import { useMutation } from '@tanstack/react-query';
import { authService } from '../../services/authService';
import type {
  ChangePasswordRequest,
  ForgotPasswordRequest,
  LoginRequest,
  RegisterRequest,
  ResetPasswordRequest,
} from '../../types/auth';

export const useLogin = () => {
  return useMutation({
    mutationFn: (params: LoginRequest) => authService.login(params),
  });
};

export const useRegister = () => {
  return useMutation({
    mutationFn: (params: RegisterRequest) => authService.register(params),
  });
};

export const useGoogleAuth = () => {
  return useMutation({
    mutationFn: (token: string) => authService.googleLogin(token),
  });
};

export const useForgotPassword = () => {
  return useMutation({
    mutationFn: (data: ForgotPasswordRequest) => authService.forgotPassword(data),
  });
};

export const useResetPassword = () => {
  return useMutation({
    mutationFn: (data: ResetPasswordRequest) => authService.resetPassword(data),
  });
};

export const useChangePassword = () => {
  return useMutation({
    mutationFn: (data: ChangePasswordRequest) => authService.changePassword(data),
  });
};
