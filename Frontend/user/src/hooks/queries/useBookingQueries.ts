import { useQuery } from '@tanstack/react-query';
import { bookingService } from '../../services/bookingService';
import { getAccessToken } from '../../utils/authSession';
import { queryKeys } from '../queryKeys';

export const useVenueAvailability = (venueId: string, date: string) => {
  return useQuery({
    queryKey: queryKeys.venueAvailability(venueId, date),
    queryFn: () => bookingService.getAvailability(venueId, date),
    enabled: !!venueId && !!date,
    refetchInterval: 1000 * 30, // Tự động refetch mỗi 30s để cập nhật giờ trống
  });
};

export const useMyBookings = () => {
  const token = getAccessToken();
  return useQuery({
    queryKey: queryKeys.myBookings,
    queryFn: () => bookingService.getMyBookings(),
    enabled: !!token,
  });
};

export const useOwnerBookings = () => {
  return useQuery({
    queryKey: queryKeys.ownerBookings,
    queryFn: () => bookingService.getOwnerBookings(),
  });
};

export const useOwnerStats = () => {
  return useQuery({
    queryKey: queryKeys.ownerStats,
    queryFn: () => bookingService.getOwnerStats(),
  });
};
