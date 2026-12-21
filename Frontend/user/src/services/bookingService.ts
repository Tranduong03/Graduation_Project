import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type {
  BookingDto,
  CourtAvailabilityDto,
  CreateBookingDto,
  OwnerDashboardStatsDto,
} from '../types/booking';

export const bookingService = {
  getAvailability: (venueId: string, date: string): Promise<CourtAvailabilityDto[]> => {
    return axiosClient
      .get(`/bookings/venues/${venueId}/availability`, { params: { date } })
      .then((res) => (res as unknown as ApiResponse<CourtAvailabilityDto[]>).data);
  },

  createBooking: (data: CreateBookingDto): Promise<BookingDto> => {
    return axiosClient
      .post('/bookings', data)
      .then((res) => (res as unknown as ApiResponse<BookingDto>).data);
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

  getPaymentUrl: (bookingId: string): Promise<string> => {
    return axiosClient
      .get(`/payments/vnpay/${bookingId}`)
      .then((res) => (res as unknown as { paymentUrl: string }).paymentUrl);
  },
};
