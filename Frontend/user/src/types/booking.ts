export interface TimeSlotDto {
  startTime: string;
  endTime: string;
  price: number;
  isAvailable: boolean;
}

export interface CourtAvailabilityDto {
  courtId: string;
  courtName: string;
  sportType: string;
  timeSlots: TimeSlotDto[];
}

export interface CreateBookingDto {
  courtId: string;
  startTime: string;
  endTime: string;
}

export interface BookingDto {
  id: string;
  venueId: string;
  venueName: string;
  venueAddress: string;
  courtId: string;
  courtName: string;
  startTime: string;
  endTime: string;
  totalPrice: number;
  status: string;
  createdAt: string;
  bookerName: string;
  bookerPhone: string;
  orderNumber: number;
  hasMatch: boolean;
  bookingType?: string;
}

export interface OwnerDashboardStatsDto {
  todayBookings: number;
  weeklyRevenue: number;
  newReviews: number;
}
