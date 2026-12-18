import { useQuery } from '@tanstack/react-query';
import { publicService } from '../../services/publicService';
import { queryKeys } from '../queryKeys';

export const usePublicVenues = (search?: string) => {
  return useQuery({
    queryKey: queryKeys.publicVenues(search),
    queryFn: () => publicService.getVenues(search),
    staleTime: 1000 * 60 * 2, // 2 phút
  });
};

export const usePublicVenueDetail = (id: string) => {
  return useQuery({
    queryKey: queryKeys.publicVenueDetail(id),
    queryFn: () => publicService.getVenueDetail(id),
    enabled: !!id,
  });
};

export const useSportCategories = () => {
  return useQuery({
    queryKey: queryKeys.sportCategories,
    queryFn: async () => {
      const list = (await publicService.getSportCategories()) || [];
      return list.filter((cat) => cat.status === true || cat.status === undefined);
    },
    staleTime: 1000 * 60 * 60, // 1 hour
  });
};
