export interface ApiResponse<T> {
  isSuccess: boolean;
  message?: string;
  data: T;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface UserListItem {
  id: string;
  username: string;
  fullName: string | null;
  email: string;
  phone: string | null;
  avatarUrl: string | null;
  status: boolean;
  trustScore: number;
  createdAt: string;
  roles: string[];
}

export interface RoleDto {
  id: string;
  roleName: string;
  description: string | null;
}

export interface UsersTableMeta {
  onToggleStatus: (userId: string) => void;
  onEditRoles: (user: UserListItem) => void;
}

export interface AdminDailyStatDto {
  date: string;
  bookingsCount: number;
  revenue: number;
  newUsersCount: number;
}

export interface AdminDashboardStatsDto {
  totalUsers: number;
  activeUsers: number;
  lockedUsers: number;
  newUsersLast30Days: number;
  totalVenues: number;
  activeVenues: number;
  inactiveVenues: number;
  pendingVenues: number;
  pendingOwnerRequests: number;
  totalBookings: number;
  confirmedBookings: number;
  todayBookings: number;
  totalRevenue: number;
  totalMatches: number;
  openMatches: number;
  activeTeams: number;
  last7Days: AdminDailyStatDto[];
  recentUsers: UserListItem[];
}

export interface AdminVenueListItemDto {
  id: string;
  name: string;
  address: string;
  contactPhone: string | null;
  description: string | null;
  ownerId: string;
  ownerName: string;
  ownerEmail: string;
  status: string;
  allowOnlineBooking?: boolean;
  suspendReason?: string | null;
  suspendedAt?: string | null;
  reviewedByAdminId?: string | null;
  reviewedAt?: string | null;
  operatingStartHour: string;
  operatingEndHour: string;
  sportTypes: string[];
  venueScale: number;
  courtCount: number;
  minPrice: number;
  averageRating: number;
  reviewCount: number;
  avatarUrl: string | null;
  createdAt: string;
}

export interface AdminVenueCourtItemDto {
  id: string;
  courtName: string;
  sportType: string;
  status: string;
}

export interface AdminVenuePriceRuleItemDto {
  dayOfWeek: number | null;
  startHour: string;
  endHour: string;
  price: number;
  sportType: string;
}

export interface AdminVenueDetailDto extends AdminVenueListItemDto {
  bankQrUrl: string | null;
  galleryImages: string[];
  courts: AdminVenueCourtItemDto[];
  priceRules: AdminVenuePriceRuleItemDto[];
}

export interface AdminBookingItemDto {
  id: string;
  orderNumber: number;
  venueId: string;
  venueName: string;
  courtId: string;
  courtName: string;
  bookerId: string;
  bookerName: string;
  bookerPhone: string | null;
  startTime: string;
  endTime: string;
  totalPrice: number;
  status: string;
  receiptUrl: string | null;
  createdAt: string;
}

export interface AdminMatchItemDto {
  id: string;
  title: string;
  hostId: string;
  hostName: string;
  sportType: string | null;
  venueName: string;
  startTime: string | null;
  endTime: string | null;
  currentPlayers: number;
  maxPlayers: number;
  feePerPlayer: number;
  status: string;
  createdAt: string;
}

export interface AdminTeamItemDto {
  id: string;
  name: string;
  sportType: string | null;
  skillLevel: string | null;
  location: string | null;
  creatorId: string;
  creatorName: string;
  memberCount: number;
  status: string;
  createdAt: string;
}

export interface AdminReviewItemDto {
  id: string;
  venueId: string;
  venueName: string;
  bookingId: string;
  userId: string;
  userName: string;
  rating: number;
  comment: string | null;
  createdAt: string;
}

export interface AdminVenueStatusResultDto {
  venueId: string;
  status: string;
  allowOnlineBooking: boolean;
  suspendReason: string | null;
  affectedUpcomingBookingsCount: number;
}

export interface AdminVenueReportItemDto {
  id: string;
  reporterId: string;
  reporterName: string;
  reporterEmail: string | null;
  venueId: string | null;
  venueName: string | null;
  venueStatus: string | null;
  bookingId: string | null;
  matchId: string | null;
  category: string;
  description: string;
  evidenceUrls: string[];
  status: string;
  adminNote: string | null;
  resolvedByAdminId: string | null;
  createdAt: string;
  resolvedAt: string | null;
}
