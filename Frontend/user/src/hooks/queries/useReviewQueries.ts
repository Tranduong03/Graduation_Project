import { useQuery } from '@tanstack/react-query';
import { reviewService } from '../../services/reviewService';
import { queryKeys } from '../queryKeys';

export const useVenueReviews = (venueId: string) => {
  return useQuery({
    queryKey: queryKeys.reviews(venueId),
    queryFn: () => reviewService.getVenueReviews(venueId),
    enabled: !!venueId,
  });
};
