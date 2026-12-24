export type SlotStatus = 'AVAILABLE' | 'HELD_BY_ME' | 'HELD_BY_OTHER' | 'BOOKED';

export interface TimeSlotDto {
  startTime: string;
  endTime: string;
  price: number;
  isAvailable: boolean;
  slotStatus?: SlotStatus;
  holdExpiresAt?: string | null;
}

export interface CourtAvailabilityDto {
  courtId: string;
  courtName: string;
  sportType: string;
  timeSlots: TimeSlotDto[];
}

export interface SlotRangeDto {
  courtId: string;
  startTime: string;
  endTime: string;
}

export interface CreateSlotHoldDto {
  venueId: string;
  slots: SlotRangeDto[];
}

export interface ReleaseSlotHoldDto {
  venueId: string;
  slots?: SlotRangeDto[];
}

export interface SlotHoldResultDto {
  venueId: string;
  holdExpiresAt: string;
  holdDurationSeconds: number;
  slots: SlotRangeDto[];
}

export interface SlotAvailabilityEventDto {
  venueId: string;
  date: string;
  courtId: string;
  startTime: string;
  endTime: string;
  userId?: string | null;
  holdExpiresAt?: string | null;
  eventType: 'HELD' | 'RELEASED' | 'BOOKED' | 'CANCELLED';
}

export interface CreateBookingDto {
  courtId: string;
  startTime: string;
  endTime: string;
  voucherCode?: string;
}

export interface BookingDto {
  id: string;
  venueId: string;
  venueName: string;
  venueAddress: string;
  venueBankQrUrl?: string | null;
  venueBankName?: string | null;
  venueBankAccountNumber?: string | null;
  venueBankAccountName?: string | null;
  courtId: string;
  courtName: string;
  startTime: string;
  endTime: string;
  totalPrice: number;
  discountAmount?: number;
  receiptUrl?: string | null;
  status: string;
  holdExpiresAt?: string | null;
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
