export interface MatchPlayerDto {
  userId: string;
  userName: string;
  status: string;
  joinedAt: string;
  isGuest?: boolean;
}

export interface MatchDto {
  id: string;
  bookingId: string | null;
  hostId: string;
  hostName: string;
  title: string;
  skillLevel: string;
  maxPlayers: number;
  currentPlayers: number;
  feePerPlayer: number;
  status: string;
  createdAt: string;
  venueName: string;
  courtName: string;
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
}
