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
