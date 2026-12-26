import { useMutation, useQueryClient } from '@tanstack/react-query';
import { matchService } from '../../services/matchService';
import type { CreateMatchDto } from '../../types/match';
import { queryKeys } from '../queryKeys';

export const useCreateMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: CreateMatchDto) => matchService.createMatch(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
    },
  });
};

export const useJoinMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) => matchService.joinMatch(matchId),
    onSuccess: (_, matchId) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(matchId) });
    },
  });
};

export const useApproveJoinRequest = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, userId }: { matchId: string; userId: string }) =>
      matchService.approveJoinRequest(matchId, userId),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(variables.matchId) });
    },
  });
};

export const useRejectJoinRequest = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, userId }: { matchId: string; userId: string }) =>
      matchService.rejectJoinRequest(matchId, userId),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(variables.matchId) });
    },
  });
};

export const useLeaveMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) => matchService.leaveMatch(matchId),
    onSuccess: (_, matchId) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(matchId) });
    },
  });
};

export const useCancelMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) => matchService.cancelMatch(matchId),
    onSuccess: (_, matchId) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(matchId) });
    },
  });
};

export const useCompleteMatch = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (matchId: string) => matchService.completeMatch(matchId),
    onSuccess: (_, matchId) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(matchId) });
    },
  });
};

export const useUpdateAttendance = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, userId, status }: { matchId: string; userId: string; status: string }) =>
      matchService.updateAttendance(matchId, userId, status),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(variables.matchId) });
    },
  });
};

export const useAddExternalPlayer = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ matchId, playerName }: { matchId: string; playerName: string }) =>
      matchService.addExternalPlayer(matchId, playerName),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.matchesAll });
      queryClient.invalidateQueries({ queryKey: queryKeys.matchDetail(variables.matchId) });
    },
  });
};
