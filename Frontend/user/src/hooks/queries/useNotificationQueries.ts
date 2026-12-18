import { useQuery } from '@tanstack/react-query';
import { notificationService } from '../../services/notificationService';
import { getAccessToken } from '../../utils/authSession';
import { queryKeys } from '../queryKeys';

export const useMyNotifications = () => {
  const token = getAccessToken();
  return useQuery({
    queryKey: queryKeys.myNotifications,
    queryFn: () => notificationService.getMyNotifications(),
    enabled: !!token,
  });
};

export const useUnreadNotificationsCount = () => {
  const token = getAccessToken();
  return useQuery({
    queryKey: queryKeys.unreadNotificationsCount,
    queryFn: () => notificationService.getUnreadCount(),
    enabled: !!token,
    refetchInterval: 1000 * 60, // Fallback refetch every 1 minute
  });
};
