import { useMutation, useQueryClient } from '@tanstack/react-query';
import { bookingService } from '../../services/bookingService';
import type {
  CreateBookingDto,
  CreateSlotHoldDto,
  ReleaseSlotHoldDto,
} from '../../types/booking';
import { queryKeys } from '../queryKeys';

export const useHoldSlots = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateSlotHoldDto) => bookingService.holdSlots(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailabilityAll });
    },
  });
};

export const useReleaseSlots = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: ReleaseSlotHoldDto) => bookingService.releaseSlots(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailabilityAll });
    },
  });
};

export const useCreateBooking = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateBookingDto) => bookingService.createBooking(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailabilityAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.myBookings });
    },
  });
};

export const useConfirmBookingPayment = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ bookingId, receiptUrl }: { bookingId: string; receiptUrl?: string }) =>
      bookingService.confirmBookingPayment(bookingId, receiptUrl),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailabilityAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.myBookings });
    },
  });
};

export const useUpdateBookingStatus = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ bookingId, status, cancelReason }: { bookingId: string; status: string; cancelReason?: string }) =>
      bookingService.updateOwnerBookingStatus(bookingId, status, cancelReason),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerBookings });
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerStats });
      queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailabilityAll });
    },
  });
};
