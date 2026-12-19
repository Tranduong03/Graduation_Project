import { useCallback, useState } from 'react';
import OwnerLayout from './OwnerLayout';
import { useOwnerBookings } from '../../hooks/queries/useBookingQueries';
import { useUpdateBookingStatus } from '../../hooks/mutations/useBookingMutations';
import BookingCard2 from '../../components/booking/BookingCard2';
import OwnerBookingToolbar from '../../components/owner/OwnerBookingToolbar';
import { TabUnderline } from '../../components/ui/AnimatedTabs';
import { useOwnerBookingFilterSort } from '../../hooks/useOwnerBookingFilterSort';
import type { BookingDto } from '../../types/booking';
import './owner.css';

const tabTransition = { type: 'tween', ease: 'easeOut', duration: 0.22 } as const;

const STATUS_TABS = [
  { label: 'Đơn ngày', value: 'DAILY' },
  { label: 'Đơn cố định', value: 'FIXED' },
  { label: 'Chờ duyệt', value: 'PENDING' },
  { label: 'Đơn hủy', value: 'CANCELLED' },
  { label: 'Tất cả', value: 'ALL' },
] as const;

export default function OwnerBookingsPage() {
  const { data: bookingsData, isLoading } = useOwnerBookings();
  const updateStatusMutation = useUpdateBookingStatus();
  const [filterStatus, setFilterStatus] = useState<string>('ALL');

  const statusPredicate = useCallback(
    (b: BookingDto) => {
      if (filterStatus === 'DAILY') {
        return (b.bookingType || 'DAILY').toUpperCase() === 'DAILY' && b.status === 'PENDING';
      }
      if (filterStatus === 'FIXED') {
        return (b.bookingType || '').toUpperCase() === 'FIXED';
      }
      if (filterStatus === 'PENDING') {
        return b.status === 'PENDING';
      }
      if (filterStatus === 'CANCELLED') {
        return b.status === 'CANCELLED';
      }
      return true;
    },
    [filterStatus]
  );

  const {
    sortedBookings,
    search,
    setSearch,
    sortBy,
    setSortBy,
    isSortOpen,
    setIsSortOpen,
  } = useOwnerBookingFilterSort(bookingsData, statusPredicate);

  const handleUpdateStatus = (id: string, status: string) => {
    updateStatusMutation.mutate({ bookingId: id, status });
  };

  return (
    <OwnerLayout title="Lịch đặt sân" showSystemHeader={true}>
      <div className="owner-bookings-wrapper">
        <div className="owner-search-tabs-container">
          <OwnerBookingToolbar
            search={search}
            onSearchChange={setSearch}
            sortBy={sortBy}
            onSortChange={(nextSort) => {
              setSortBy(nextSort);
              setIsSortOpen(false);
            }}
            isSortOpen={isSortOpen}
            onToggleSortOpen={() => setIsSortOpen((prev) => !prev)}
          />

          <div className="owner-venue-tabs-bar">
            {STATUS_TABS.map((tab) => (
              <button
                type="button"
                key={tab.value}
                onClick={() => setFilterStatus(tab.value)}
                className={`owner-venue-tab ${filterStatus === tab.value ? 'active' : ''}`}
              >
                {tab.label}
                {filterStatus === tab.value && (
                  <TabUnderline
                    layoutId="ownerBookingsTabUnderline"
                    color="#dee4d8"
                    height="1.5px"
                    left={0}
                    right={0}
                    transition={tabTransition}
                  />
                )}
              </button>
            ))}
          </div>
        </div>

        {isLoading ? (
          <div className="admin-loading">
            <div className="admin-spinner" />
            <p className="owner-loading-text">Đang tải danh sách...</p>
          </div>
        ) : sortedBookings.length === 0 ? (
          <div className="owner-empty-placeholder">
            <div className="owner-empty-title">Không tìm thấy đơn đặt sân nào</div>
            <p className="owner-empty-desc">Không có đơn đặt sân nào khớp với bộ lọc hiện tại.</p>
          </div>
        ) : (
          <div className="owner-cards-list">
            {sortedBookings.map((b, idx) => {
              const isPending = b.status === 'PENDING';
              const isConfirmed = b.status === 'CONFIRMED';

              return (
                <BookingCard2
                  key={b.id}
                  booking={{
                    id: b.id,
                    customerName: b.bookerName || 'Khách vãng lai',
                    courtName: b.courtName,
                    startTime: b.startTime,
                    endTime: b.endTime,
                    bookingType: b.bookingType || 'DAILY',
                    paymentStatus: isConfirmed ? 'PAID' : 'UNPAID',
                    isExpiringSoon: false,
                    orderNumber: b.orderNumber,
                    status: b.status,
                  }}
                  index={idx}
                  onConfirm={isPending ? (id) => handleUpdateStatus(id, 'CONFIRMED') : undefined}
                  isConfirming={updateStatusMutation.isPending}
                />
              );
            })}
          </div>
        )}
      </div>
    </OwnerLayout>
  );
}
