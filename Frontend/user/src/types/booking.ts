export type SlotStatus = 'AVAILABLE' | 'HELD_BY_ME' | 'HELD_BY_OTHER' | 'BOOKED' | 'BLOCKED';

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
  eventType: 'HELD' | 'RELEASED' | 'BOOKED' | 'CANCELLED' | 'BLOCKED';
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
  customerName?: string | null;
  customerPhone?: string | null;
  note?: string | null;
  cancelReason?: string | null;
  createdByOwnerId?: string | null;
  monthlyContractId?: string | null;
  orderNumber: number;
  hasMatch: boolean;
  bookingType?: string;
}

export interface InvoicePosItemDto {
  posOrderId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  orderStatus: string;
}

export interface BookingInvoiceDto {
  bookingId: string;
  orderNumber: number;
  venueId: string;
  venueName: string;
  venueAddress: string;
  venuePhone?: string | null;
  venueBankName?: string | null;
  venueBankAccountNumber?: string | null;
  venueBankAccountName?: string | null;
  venueBankQrUrl?: string | null;
  courtId: string;
  courtName: string;
  sportType?: string;
  startTime: string;
  endTime: string;
  customerName: string;
  customerPhone: string;
  customerAvatarUrl?: string | null;
  note?: string | null;
  status: string;
  cancelReason?: string | null;
  receiptUrl?: string | null;
  monthlyContractId?: string | null;
  createdByOwner?: boolean;
  hasMatch?: boolean;
  matchId?: string | null;
  basePrice: number;
  discountAmount: number;
  courtAmount: number;
  posItems: InvoicePosItemDto[];
  posAmount: number;
  grandTotal: number;
  createdAt: string;
}

export interface OwnerDashboardStatsDto {
  todayBookings: number;
  weeklyRevenue: number;
  newReviews: number;
}
