import { useCallback, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import OwnerLayout from './OwnerLayout';
import { useOwnerBookings } from '../../hooks/queries/useBookingQueries';
import { useUpdateBookingStatus } from '../../hooks/mutations/useBookingMutations';
import { useActiveOwnerVenue } from '../../hooks/useActiveOwnerVenue';
import { ownerOperationsService } from '../../services/ownerOperationsService';
import BookingCard2 from '../../components/booking/BookingCard2';
import OwnerBookingToolbar from '../../components/owner/OwnerBookingToolbar';
import { TabUnderline } from '../../components/ui/AnimatedTabs';
import { useOwnerBookingFilterSort } from '../../hooks/useOwnerBookingFilterSort';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage, type BookingDto } from '../../types';
import subStyles from './subfeatures/OwnerSubFeature.module.css';
import './owner.css';

const tabTransition = { type: 'tween', ease: 'easeOut', duration: 0.22 } as const;
type ApprovalTab = 'BOOKING' | 'SERVICE_ORDER';

const formatVnd = (n: number) => `${new Intl.NumberFormat('vi-VN').format(n)} đ`;

export default function OwnerBookingServicesPage() {
  const { toast } = useToast();
  const queryClient = useQueryClient();
  const { venueId } = useActiveOwnerVenue();
  const { data: bookingsData, isLoading } = useOwnerBookings();
  const updateStatusMutation = useUpdateBookingStatus();
  const [approvalTab, setApprovalTab] = useState<ApprovalTab>('BOOKING');

  const { data: pendingServiceOrders = [], isLoading: isLoadingOrders } = useQuery({
    queryKey: ['owner', 'pos-orders', venueId, 'PENDING'],
    queryFn: () => ownerOperationsService.getPosOrders(venueId, 'PENDING'),
    enabled: Boolean(venueId),
  });

  const updateOrderStatusMutation = useMutation({
    mutationFn: ({ orderId, status }: { orderId: string; status: string }) =>
      ownerOperationsService.updatePosOrderStatus(venueId, orderId, status),
    onSuccess: () => {
      toast.success('Đã cập nhật đơn dịch vụ.');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'pos-orders', venueId] });
      void queryClient.invalidateQueries({ queryKey: ['owner', 'products', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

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
    { label: `Duyệt đơn dịch vụ (${pendingServiceOrders.length})`, value: 'SERVICE_ORDER' },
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

        {approvalTab === 'SERVICE_ORDER' ? (
          isLoadingOrders ? (
            <div className="admin-loading">
              <div className="admin-spinner" />
              <p className="owner-loading-text">Đang tải đơn dịch vụ...</p>
            </div>
          ) : pendingServiceOrders.length === 0 ? (
            <div className="owner-empty-placeholder">
              <div className="owner-empty-title">Không có đơn dịch vụ chờ duyệt</div>
              <p className="owner-empty-desc">Tất cả hóa đơn dịch vụ POS đã được xử lý.</p>
            </div>
          ) : (
            <div className={subStyles.wrapper}>
              {pendingServiceOrders.map((order) => (
                <div key={order.id} className={subStyles.card}>
                  <div className={subStyles.rowItem}>
                    <div>
                      <div className={subStyles.itemTitle}>
                        {order.courtName || 'Khách tại quầy'} • {formatVnd(order.totalAmount)}
                      </div>
                      <div className={subStyles.itemMeta}>
                        {order.items.map((i) => `${i.productName} ×${i.quantity}`).join(', ')}
                      </div>
                    </div>
                    <div className={subStyles.actionsRow}>
                      <button
                        type="button"
                        className={subStyles.primaryBtn}
                        onClick={() => updateOrderStatusMutation.mutate({ orderId: order.id, status: 'PAID' })}
                      >
                        Duyệt thu tiền
                      </button>
                      <button
                        type="button"
                        className={subStyles.dangerBtn}
                        onClick={() => updateOrderStatusMutation.mutate({ orderId: order.id, status: 'CANCELLED' })}
                      >
                        Hủy
                      </button>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )
        ) : isLoading ? (
          <div className="admin-loading">
            <div className="admin-spinner" />
            <p className="owner-loading-text">Đang tải danh sách...</p>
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
                  paymentStatus:
                    b.status === 'CONFIRMED' || b.status === 'COMPLETED' || Boolean(b.receiptUrl)
                      ? 'PAID'
                      : 'UNPAID',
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
