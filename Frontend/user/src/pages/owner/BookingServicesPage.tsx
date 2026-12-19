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
type ApprovalTab = 'BOOKING' | 'SERVICE' | 'MEMBER_CARD' | 'SERVICE_ORDER';

export default function OwnerBookingServicesPage() {
  const { data: bookingsData, isLoading } = useOwnerBookings();
  const updateStatusMutation = useUpdateBookingStatus();
  const [approvalTab, setApprovalTab] = useState<ApprovalTab>('BOOKING');

  const pendingPredicate = useCallback((b: BookingDto) => b.status === 'PENDING', []);

  const {
    bookings,
    sortedBookings,
    search,
    setSearch,
    sortBy,
    setSortBy,
    isSortOpen,
    setIsSortOpen,
  } = useOwnerBookingFilterSort(bookingsData, pendingPredicate);

  const pendingCount = bookings.filter(pendingPredicate).length;

  const handleUpdateStatus = (id: string, status: string) => {
    updateStatusMutation.mutate({ bookingId: id, status });
  };

  const tabs: { label: string; value: ApprovalTab }[] = [
    { label: `Đơn cần duyệt (${pendingCount})`, value: 'BOOKING' },
    { label: 'Dịch vụ cần duyệt (0)', value: 'SERVICE' },
    { label: 'Thẻ hội viên cần (0)', value: 'MEMBER_CARD' },
    { label: 'Duyệt đơn dịch vụ (0)', value: 'SERVICE_ORDER' },
  ];

  return (
    <OwnerLayout title="Dịch vụ" showSystemHeader={true}>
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
            {tabs.map((tab) => (
              <button
                type="button"
                key={tab.value}
                onClick={() => setApprovalTab(tab.value)}
                className={`owner-venue-tab ${approvalTab === tab.value ? 'active' : ''}`}
              >
                {tab.label}
                {approvalTab === tab.value && (
                  <TabUnderline
                    layoutId="ownerServicesTabUnderline"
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
        ) : approvalTab !== 'BOOKING' ? (
          <div className="owner-empty-placeholder">
            <div className="owner-empty-title">Tính năng đang phát triển</div>
            <p className="owner-empty-desc">Tính năng duyệt này sẽ được cập nhật trong phiên bản tiếp theo.</p>
          </div>
        ) : sortedBookings.length === 0 ? (
          <div className="owner-empty-placeholder">
            <div className="owner-empty-title">Không tìm thấy đơn hàng cần duyệt</div>
            <p className="owner-empty-desc">Không có đơn đặt sân nào đang chờ duyệt.</p>
          </div>
        ) : (
          <div className="owner-cards-list">
            {sortedBookings.map((b, idx) => (
              <BookingCard2
                key={b.id}
                booking={{
                  id: b.id,
                  customerName: b.bookerName || 'Khách vãng lai',
                  courtName: b.courtName,
                  startTime: b.startTime,
                  endTime: b.endTime,
                  bookingType: b.bookingType || 'DAILY',
                  paymentStatus: 'UNPAID',
                  isExpiringSoon: false,
                  orderNumber: b.orderNumber,
                  status: b.status,
                }}
                index={idx}
                onConfirm={(id) => handleUpdateStatus(id, 'CONFIRMED')}
                isConfirming={updateStatusMutation.isPending}
              />
            ))}
          </div>
        )}
      </div>
    </OwnerLayout>
  );
}
