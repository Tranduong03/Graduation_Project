import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type {
  PublicVenueDetailDto,
  PublicVenueDto,
  SportCategoryDto,
} from '../types/venue';

export const publicService = {
  getVenues: (search?: string): Promise<PublicVenueDto[]> => {
    const params = search ? { search } : {};
    return axiosClient
      .get('/public/venues', { params })
      .then((res) => (res as unknown as ApiResponse<PublicVenueDto[]>).data);
  },

  getVenueDetail: (id: string): Promise<PublicVenueDetailDto> => {
    return axiosClient
      .get(`/public/venues/${id}`)
      .then((res) => (res as unknown as ApiResponse<PublicVenueDetailDto>).data);
  },

  getSportCategories: (): Promise<SportCategoryDto[]> => {
    return axiosClient.get('/sport-categories') as unknown as Promise<SportCategoryDto[]>;
  },
};
