export type MatchApprovalMode = 'MANUAL' | 'AUTO_ALL' | 'AUTO_CRITERIA';

export interface MatchApprovalCriteriaDto {
  requireSkillMatch: boolean;
  minExperienceMonths?: number | null;
  minTrustScore?: number | null;
  minCompletedMatches?: number | null;
  requireGenderMatch: boolean;
  fallbackToManual: boolean;
}

export interface MatchPlayerDto {
  userId: string;
  userName: string;
  status: string;
  joinedAt: string;
  isGuest?: boolean;
  autoApprovalNotes?: string | null;
  trustScore?: number | null;
  noShowCount?: number | null;
  completedMatchesCount?: number | null;
  sportsLevel?: string | null;
  experienceMonths?: number | null;
}

export interface MatchDto {
  id: string;
  bookingId: string | null;
  bookingStatus?: string | null;
  isVerifiedVenueBooking?: boolean;
  hostId: string;
  hostName: string;
  title: string;
  skillLevel: string;
  maxPlayers: number;
  currentPlayers: number;
  showPlayerCount?: boolean;
  isPlayerCountHidden?: boolean;
  isFull?: boolean;
  approvalMode?: MatchApprovalMode | string;
  approvalCriteria?: MatchApprovalCriteriaDto | null;
  detachedFromBookingReason?: string | null;
  feePerPlayer: number;
  status: string;
  createdAt: string;
  venueName: string;
  courtName: string;
  venueAddress?: string | null;
  startTime: string;
  endTime: string;
  province?: string | null;
  district?: string | null;
  googleMapUrl?: string | null;
  courtCount?: number;
  genderPreference?: string;
  maleFee?: number;
  femaleFee?: number;
  feeVariance?: number;
  maleSkillLevels?: string | null;
  femaleSkillLevels?: string | null;
  maleSkillNotes?: string | null;
  femaleSkillNotes?: string | null;
  players: MatchPlayerDto[];
}

export interface CreateMatchDto {
  bookingId?: string | null;
  title: string;
  skillLevel: string;
  maxPlayers: number;
  feePerPlayer: number;
  customVenueName?: string;
  customCourtName?: string;
  customStartTime?: string;
  customEndTime?: string;
  sportType?: string;
  province?: string | null;
  district?: string | null;
  googleMapUrl?: string | null;
  courtCount?: number;
  genderPreference?: string;
  maleFee?: number;
  femaleFee?: number;
  feeVariance?: number;
  maleSkillLevels?: string | null;
  femaleSkillLevels?: string | null;
  maleSkillNotes?: string | null;
  femaleSkillNotes?: string | null;
  showPlayerCount?: boolean;
  approvalMode?: MatchApprovalMode;
  approvalCriteria?: MatchApprovalCriteriaDto | null;
}
