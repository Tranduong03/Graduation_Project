export interface PublicCourtDto {
  id: string;
  courtName: string;
  status: string;
  sportType: string;
}

export interface PublicPriceRuleDto {
  dayOfWeek: number | null;
  startHour: string;
  endHour: string;
  price: number;
  description?: string | null;
  sportType: string;
}

export interface PublicVenueDto {
  id: string;
  name: string;
  address: string;
  description?: string | null;
  operatingStartHour: string;
  operatingEndHour: string;
  venueScale: number;
  distance?: string | null;
  minPrice: number;
  rating: number;
  reviewCount: number;
  avatarUrl?: string | null;
  coverUrl?: string | null;
  allowOnlineBooking?: boolean;
  zaloContact?: string | null;
  sportTypes: string[];
}

export interface PublicVenueDetailDto extends PublicVenueDto {
  bankQrUrl?: string | null;
  contactPhone?: string | null;
  contactPhone2?: string | null;
  galleryImages: string[];
  courts: PublicCourtDto[];
  priceRules: PublicPriceRuleDto[];
}

export interface SportCategoryDto {
  id: number;
  name: string;
  color: string;
  icon: string;
  status?: boolean;
}

export interface FavoriteVenueDto {
  venueId: string;
  venueName: string;
  address: string;
  imageUrl?: string | null;
  rating: number;
  minPrice: number;
  addedAt: string;
}

export interface VenueImageDto {
  id: string;
  imageUrl: string;
  imageType: string;
}

export interface OwnerVenueDto {
  id: string;
  name: string;
  address: string;
  description?: string | null;
  operatingStartHour?: string;
  operatingEndHour?: string;
  status: string;
  allowOnlineBooking?: boolean;
  zaloContact?: string | null;
  suspendReason?: string | null;
  venueScale: number;
  contactPhone?: string | null;
  contactPhone2?: string | null;
  bankQrUrl?: string | null;
  sportTypes: string[];
  images: VenueImageDto[];
}

export interface UpdateVenueDto {
  name: string;
  address: string;
  description?: string | null;
  contactPhone?: string | null;
  contactPhone2?: string | null;
  bankQrUrl?: string | null;
  operatingStartHour: string;
  operatingEndHour: string;
  allowOnlineBooking?: boolean;
  zaloContact?: string | null;
  sportTypes: string[];
}

export interface CourtBlockDto {
  id: string;
  venueId: string;
  courtId?: string | null;
  courtName: string;
  startTime: string;
  endTime: string;
  blockType: string;
  reason?: string | null;
  createdAt: string;
}

export interface CreateCourtBlockDto {
  courtId?: string | null;
  startTime: string;
  endTime: string;
  blockType?: string;
  reason?: string;
}

export interface CourtDto {
  id: string;
  venueId: string;
  courtName: string;
  status: string;
  sportType: string;
}

export interface CreateCourtDto {
  courtName: string;
  status?: string;
  sportType?: string;
}

export interface UpdateCourtDto {
  courtName: string;
  status: string;
  sportType?: string;
}

export interface PriceRuleDto {
  id: string;
  dayOfWeek: number | null;
  startHour: string;
  endHour: string;
  price: number;
  description?: string | null;
  sportType: string;
}

export interface UpsertPriceRuleDto {
  id?: string | null;
  dayOfWeek: number | null;
  startHour: string;
  endHour: string;
  price: number;
  description?: string | null;
  sportType: string;
}

export interface OwnerOnboardingStatusDto {
  onboardingStatus: string;
  verificationStatus: string;
  currentStep: number;
  draftData?: string | null;
  rejectReason?: string | null;
}

export type OwnerOnboardingPayload = {
  step?: number;
  draftData?: string;
} & Record<string, unknown>;
