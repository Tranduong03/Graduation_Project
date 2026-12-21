import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type { NotificationDto } from '../types/notification';

export const notificationService = {
  getMyNotifications: (): Promise<NotificationDto[]> => {
    return axiosClient
      .get('/notifications')
      .then((res) => (res as unknown as ApiResponse<NotificationDto[]>).data);
  },

  getUnreadCount: (): Promise<number> => {
    return axiosClient
      .get('/notifications/unread-count')
      .then((res) => (res as unknown as ApiResponse<number>).data);
  },

  markAsRead: (id: string): Promise<boolean> => {
    return axiosClient
      .patch(`/notifications/${id}/read`)
      .then((res) => Boolean((res as unknown as ApiResponse<boolean>).isSuccess ?? true));
  },

  markAllAsRead: (): Promise<boolean> => {
    return axiosClient
      .patch('/notifications/read-all')
      .then((res) => Boolean((res as unknown as ApiResponse<boolean>).isSuccess ?? true));
  },
};
