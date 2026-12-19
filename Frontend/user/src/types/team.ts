export interface TeamMemberDto {
  userId: string;
  userName: string;
  role: 'CAPTAIN' | 'MEMBER' | string;
  status: 'PENDING' | 'APPROVED' | 'REJECTED' | string;
  joinedAt: string;
}

export interface TeamDto {
  id: string;
  name: string;
  description?: string | null;
  sportType?: string | null;
  skillLevel?: string | null;
  location?: string | null;
  avatarUrl?: string | null;
  creatorId: string;
  creatorName: string;
  memberCount: number;
  members?: TeamMemberDto[];
}
