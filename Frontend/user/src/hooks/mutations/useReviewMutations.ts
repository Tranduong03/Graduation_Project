import { useMutation, useQueryClient } from '@tanstack/react-query';
import { reviewService, type CreateReviewDto } from '../../services/reviewService';
import { queryKeys } from '../queryKeys';

export const useCreateReview = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateReviewDto) => reviewService.createReview(data),
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.reviews(data.venueId) });
      queryClient.invalidateQueries({ queryKey: queryKeys.publicVenueDetail(data.venueId) });
      queryClient.invalidateQueries({ queryKey: queryKeys.myBookings });
    },
  });
};
