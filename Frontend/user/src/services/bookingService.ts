import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type {
  BookingDto,
  CourtAvailabilityDto,
  CreateBookingDto,
  CreateSlotHoldDto,
  OwnerDashboardStatsDto,
  ReleaseSlotHoldDto,
  SlotHoldResultDto,
} from '../types/booking';

export const bookingService = {
  getAvailability: (venueId: string, date: string): Promise<CourtAvailabilityDto[]> => {
    return axiosClient
      .get(`/bookings/venues/${venueId}/availability`, { params: { date } })
      .then((res) => (res as unknown as ApiResponse<CourtAvailabilityDto[]>).data);
  },

  holdSlots: (data: CreateSlotHoldDto): Promise<SlotHoldResultDto> => {
    return axiosClient
      .post('/bookings/holds', data)
      .then((res) => (res as unknown as ApiResponse<SlotHoldResultDto>).data);
  },

  releaseSlots: (data: ReleaseSlotHoldDto): Promise<void> => {
    return axiosClient.post('/bookings/holds/release', data).then(() => undefined);
  },

  createBooking: (data: CreateBookingDto): Promise<BookingDto> => {
    return axiosClient
      .post('/bookings', data)
      .then((res) => (res as unknown as ApiResponse<BookingDto>).data);
  },

  confirmBookingPayment: (bookingId: string, receiptUrl?: string): Promise<BookingDto> => {
    return axiosClient
      .post(`/bookings/${bookingId}/confirm-payment`, receiptUrl ? { receiptUrl } : {})
      .then((res) => (res as unknown as ApiResponse<BookingDto>).data);
  },

  getBookingById: (bookingId: string): Promise<BookingDto> => {
    return axiosClient
      .get(`/bookings/${bookingId}`)
      .then((res) => (res as unknown as ApiResponse<BookingDto>).data);
  },

  cancelBooking: (bookingId: string): Promise<void> => {
    return axiosClient.post(`/bookings/${bookingId}/cancel`).then(() => undefined);
  },

  getMyBookings: (): Promise<BookingDto[]> => {
    return axiosClient
      .get('/bookings/my-bookings')
      .then((res) => (res as unknown as ApiResponse<BookingDto[]>).data);
  },

  getOwnerBookings: (): Promise<BookingDto[]> => {
    return axiosClient
      .get('/bookings/owner')
      .then((res) => (res as unknown as ApiResponse<BookingDto[]>).data);
  },

  updateOwnerBookingStatus: (bookingId: string, status: string): Promise<BookingDto | null> => {
    return axiosClient
      .put(`/bookings/owner/${bookingId}/status`, { status })
      .then((res) => (res as unknown as ApiResponse<BookingDto | null>).data);
  },

  getOwnerStats: (): Promise<OwnerDashboardStatsDto> => {
    return axiosClient
      .get('/bookings/owner/stats')
      .then((res) => (res as unknown as ApiResponse<OwnerDashboardStatsDto>).data);
  },
};
