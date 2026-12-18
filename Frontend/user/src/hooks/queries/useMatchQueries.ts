import { useQuery } from '@tanstack/react-query';
import { matchService } from '../../services/matchService';
import { queryKeys } from '../queryKeys';

export const useAllMatches = (status?: string) => {
  return useQuery({
    queryKey: queryKeys.matches(status),
    queryFn: () => matchService.getAllMatches(status),
  });
};

export const useMatchDetail = (matchId: string) => {
  return useQuery({
    queryKey: queryKeys.matchDetail(matchId),
    queryFn: () => matchService.getMatchDetail(matchId),
    enabled: !!matchId,
  });
};
