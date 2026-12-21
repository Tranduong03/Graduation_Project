import { useMemo, useState } from 'react';
import { useMyVenues } from './queries/useOwnerQueries';

export function useActiveOwnerVenue() {
  const { data: venues = [], isLoading } = useMyVenues();
  const [selectedVenueId, setSelectedVenueId] = useState<string>('');

  const activeVenue = useMemo(() => {
    if (venues.length === 0) return null;
    return venues.find((v) => v.id === selectedVenueId) ?? venues[0];
  }, [venues, selectedVenueId]);

  return {
    venues,
    activeVenue,
    venueId: activeVenue?.id ?? '',
    setSelectedVenueId,
    isLoading,
  };
}
