import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type { FavoriteVenueDto } from '../types/venue';

export const favoriteService = {
  getMyFavorites: (): Promise<FavoriteVenueDto[]> => {
    return axiosClient
      .get('/favorite-venues')
      .then((res) => (res as unknown as ApiResponse<FavoriteVenueDto[]>).data);
  },

  toggleFavorite: (venueId: string): Promise<{ isFavorite: boolean }> => {
    return axiosClient
      .post(`/favorite-venues/${venueId}/toggle`)
      .then((res) => (res as unknown as ApiResponse<{ isFavorite: boolean }>).data);
  },
};
