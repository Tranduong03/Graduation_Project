export interface ApiResponse<T> {
  isSuccess?: boolean;
  message?: string;
  data: T;
}

export interface ApiMessageResponse {
  isSuccess?: boolean;
  message?: string;
}

export interface ApiErrorShape {
  response?: {
    status?: number;
    data?: {
      message?: string;
      isSuccess?: boolean;
    };
  };
  message?: string;
}

export function getApiErrorMessage(error: unknown, fallback = 'Đã xảy ra lỗi'): string {
  if (!error || typeof error !== 'object') return fallback;
  const err = error as ApiErrorShape;
  return err.response?.data?.message || err.message || fallback;
}
