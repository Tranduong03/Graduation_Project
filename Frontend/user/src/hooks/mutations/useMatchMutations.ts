import { useMutation, useQueryClient } from '@tanstack/react-query';
import { matchService } from '../../services/matchService';

export const useCreateMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: { 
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
    }) => matchService.createMatch(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
    }
  });
};

export const useJoinMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) => matchService.joinMatch(matchId),
    onSuccess: (_, matchId) => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
      queryClient.invalidateQueries({ queryKey: ['matchDetail', matchId] });
    }
  });
};

export const useApproveJoinRequest = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, userId }: { matchId: string, userId: string }) => 
      matchService.approveJoinRequest(matchId, userId),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
      queryClient.invalidateQueries({ queryKey: ['matchDetail', variables.matchId] });
    }
  });
};

export const useRejectJoinRequest = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, userId }: { matchId: string, userId: string }) => 
      matchService.rejectJoinRequest(matchId, userId),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
      queryClient.invalidateQueries({ queryKey: ['matchDetail', variables.matchId] });
    }
  });
};

export const useLeaveMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) => matchService.leaveMatch(matchId),
    onSuccess: (_, matchId) => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
      queryClient.invalidateQueries({ queryKey: ['matchDetail', matchId] });
    }
  });
};

export const useCancelMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) => matchService.cancelMatch(matchId),
    onSuccess: (_, matchId) => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
      queryClient.invalidateQueries({ queryKey: ['matchDetail', matchId] });
    }
  });
};

export const useUpdateAttendance = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, userId, status }: { matchId: string; userId: string; status: string }) => 
      matchService.updateAttendance(matchId, userId, status),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
      queryClient.invalidateQueries({ queryKey: ['matchDetail', variables.matchId] });
    }
  });
};

export const useAddExternalPlayer = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, playerName }: { matchId: string; playerName: string }) => 
      matchService.addExternalPlayer(matchId, playerName),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: ['matches'] });
      queryClient.invalidateQueries({ queryKey: ['matchDetail', variables.matchId] });
    }
  });
};
