export interface VenueProductDto {
  id: string;
  venueId: string;
  name: string;
  category: string;
  stock: number;
  costPrice: number;
  sellPrice: number;
  lowStockAlert: number;
  isLowStock: boolean;
}

export interface CreateVenueProductDto {
  name: string;
  category: string;
  stock: number;
  costPrice: number;
  sellPrice: number;
  lowStockAlert?: number;
}

export interface PosOrderItemDto {
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface PosOrderDto {
  id: string;
  venueId: string;
  courtId: string | null;
  courtName: string | null;
  totalAmount: number;
  totalCost: number;
  status: string;
  note: string | null;
  createdAt: string;
  items: PosOrderItemDto[];
}

export interface CreatePosOrderDto {
  courtId?: string | null;
  bookingId?: string | null;
  status?: 'PAID' | 'PENDING';
  note?: string;
  items: { productId: string; quantity: number }[];
}

export interface VoucherDto {
  id: string;
  venueId: string;
  code: string;
  discountPercent: number;
  maxUse: number;
  usedCount: number;
  expiryDate: string;
  status: string;
  isExpired: boolean;
}

export interface CreateVoucherDto {
  code: string;
  discountPercent: number;
  maxUse: number;
  expiryDate: string;
}

export interface ValidateVoucherResultDto {
  isValid: boolean;
  code: string;
  discountPercent: number;
  discountAmount: number;
  finalAmount: number;
}

export interface MonthlyContractDto {
  id: string;
  venueId: string;
  courtId: string;
  courtName: string;
  bookerId?: string | null;
  isLinkedAccount?: boolean;
  customerName: string;
  customerPhone: string;
  daysOfWeek: number[];
  selectedDates?: string[];
  startHour: string;
  endHour: string;
  startDate: string;
  endDate: string;
  totalPrice: number;
  note?: string | null;
  status: string;
  generatedBookingsCount: number;
  createdAt: string;
}

export interface CreateMonthlyContractDto {
  courtId: string;
  customerName: string;
  customerPhone: string;
  daysOfWeek: number[];
  selectedDates?: string[];
  startHour: string;
  endHour: string;
  startDate: string;
  endDate: string;
  totalPrice: number;
  note?: string;
  status?: 'PENDING' | 'PAID';
}

export interface OwnerCustomerDto {
  userId: string | null;
  isLinkedAccount?: boolean;
  name: string;
  phone: string;
  totalBookings: number;
  totalSpend: number;
  tier: string;
  lastBookingAt: string | null;
}

export interface OwnerAnalyticsDailyDto {
  date: string;
  bookingRevenue: number;
  posRevenue: number;
  bookingsCount: number;
}

export interface OwnerAnalyticsDto {
  from: string;
  to: string;
  bookingRevenue: number;
  posRevenue: number;
  posCost: number;
  monthlyContractRevenue: number;
  totalRevenue: number;
  estimatedProfit: number;
  totalBookings: number;
  totalPosOrders: number;
  dailySeries: OwnerAnalyticsDailyDto[];
}
