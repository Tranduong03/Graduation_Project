import axiosClient from '../api/axiosClient';

export const authService = {
  login: (data: any) => {
    return axiosClient.post('/Auth/login', data);
  },
  
  register: (data: any) => {
    return axiosClient.post('/Auth/register', data);
  },
  
  googleLogin: (token: string) => {
    return axiosClient.post('/Auth/google-login', { token });
  },

  forgotPassword: (data: { email: string }) => {
    return axiosClient.post('/Auth/forgot-password', data);
  },

  resetPassword: (data: { email: string; otp: string; newPassword: string }) => {
    return axiosClient.post('/Auth/reset-password', data);
  },

  changePassword: (data: any) => {
    return axiosClient.put('/Auth/change-password', data);
  }
};
