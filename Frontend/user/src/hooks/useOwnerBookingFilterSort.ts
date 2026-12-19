import { useEffect, useMemo, useState } from 'react';
import type { BookingDto } from '../types/booking';

export type BookingSortBy = 'DATE' | 'CODE';

export function useOwnerBookingFilterSort(
  bookingsData: BookingDto[] | undefined,
  predicate?: (booking: BookingDto) => boolean
) {
  const [search, setSearch] = useState('');
  const [sortBy, setSortBy] = useState<BookingSortBy>('DATE');
  const [isSortOpen, setIsSortOpen] = useState(false);

  useEffect(() => {
    const handleOutsideClick = (e: MouseEvent) => {
      const target = e.target as HTMLElement | null;
      if (!target?.closest('.owner-sort-select-wrapper')) {
        setIsSortOpen(false);
      }
    };
    document.addEventListener('click', handleOutsideClick);
    return () => document.removeEventListener('click', handleOutsideClick);
  }, []);

  const bookings = useMemo(() => bookingsData ?? [], [bookingsData]);

  const sortedBookings = useMemo(() => {
    const query = search.trim().toLowerCase();
    const filtered = bookings.filter((b) => {
      if (predicate && !predicate(b)) {
        return false;
      }
      if (!query) {
        return true;
      }
      return (
        (b.bookerName || '').toLowerCase().includes(query) ||
        (b.bookerPhone || '').includes(search) ||
        (b.id || '').toLowerCase().includes(query) ||
        (b.orderNumber?.toString() || '').includes(search)
      );
    });

    return [...filtered].sort((a, b) => {
      if (sortBy === 'DATE') {
        const dateA = new Date(a.createdAt || a.startTime).getTime();
        const dateB = new Date(b.createdAt || b.startTime).getTime();
        return dateB - dateA;
      }
      return (b.orderNumber || 0) - (a.orderNumber || 0);
    });
  }, [bookings, predicate, search, sortBy]);

  return {
    bookings,
    sortedBookings,
    search,
    setSearch,
    sortBy,
    setSortBy,
    isSortOpen,
    setIsSortOpen,
  };
}
