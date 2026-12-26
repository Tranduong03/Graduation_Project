import axios from 'axios';
import { API_BASE_URL } from './apiConfig';
import { refreshAccessToken } from '../utils/auth';
import { getAccessToken } from '../utils/authSession';

const axiosClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Add a request interceptor
axiosClient.interceptors.request.use(
  (config) => {
    const token = getAccessToken();
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Add a response interceptor
axiosClient.interceptors.response.use(
  (response) => {
    return response.data;
  },
  async (error) => {
    const originalRequest = error.config;
    const isRetry = originalRequest._retry || originalRequest.headers?.['X-Retry'] === 'true';

    // Tránh vòng lặp vô tận nếu api auth trả về 401; không refresh/đăng xuất khi lỗi 403 (thiếu quyền / tài khoản bị khóa)
    const reqUrl = (originalRequest.url || '').toLowerCase();
    if (
      error.response &&
      error.response.status === 401 &&
      !isRetry &&
      !reqUrl.includes('/auth/refresh') &&
      !reqUrl.includes('/auth/login') &&
      !reqUrl.includes('/auth/google-login')
    ) {
      originalRequest._retry = true;
      if (originalRequest.headers) {
        originalRequest.headers['X-Retry'] = 'true';
      }

      try {
        const newAccessToken = await refreshAccessToken();
        if (newAccessToken) {
          originalRequest.headers.Authorization = `Bearer ${newAccessToken}`;
          return axiosClient(originalRequest);
        }
      } catch (err) {
        console.error('Không thể refresh token tự động hoặc gửi lại request:', err);
      }

      // Nếu refresh token thất bại hoặc không tồn tại token, chuyển hướng về trang login
      if (window.location.pathname !== '/login') {
        window.location.href = '/login';
      }
      return Promise.reject(error);
    }

    return Promise.reject(error);
  }
);

export default axiosClient;

