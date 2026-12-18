import { useQuery } from '@tanstack/react-query';
import { favoriteService } from '../../services/favoriteService';
import { getAccessToken } from '../../utils/authSession';
import { queryKeys } from '../queryKeys';

export const useFavoriteVenues = (enabled = true) => {
  const token = getAccessToken();
  return useQuery({
    queryKey: queryKeys.favorites,
    queryFn: () => favoriteService.getMyFavorites(),
    enabled: enabled && Boolean(token),
  });
};
