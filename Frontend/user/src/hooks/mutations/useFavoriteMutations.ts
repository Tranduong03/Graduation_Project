import { useMutation, useQueryClient } from '@tanstack/react-query';
import { favoriteService } from '../../services/favoriteService';
import { queryKeys } from '../queryKeys';

export const useToggleFavorite = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (venueId: string) => favoriteService.toggleFavorite(venueId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.favorites });
    },
  });
};
