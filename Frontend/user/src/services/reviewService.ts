import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type { CreateReviewDto, ReviewDto } from '../types/review';

export type { CreateReviewDto, ReviewDto };

export const reviewService = {
  getVenueReviews: async (venueId: string): Promise<ReviewDto[]> => {
    const res = (await axiosClient.get(`/reviews/venue/${venueId}`)) as unknown as ApiResponse<ReviewDto[]>;
    return res.data;
  },

  createReview: async (data: CreateReviewDto): Promise<ReviewDto> => {
    const res = (await axiosClient.post('/reviews', data)) as unknown as ApiResponse<ReviewDto>;
    return res.data;
  },
};
