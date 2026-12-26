import { useCallback, useState } from 'react';
import { Plus } from 'lucide-react';
import OwnerLayout from './OwnerLayout';
import { useOwnerBookings } from '../../hooks/queries/useBookingQueries';
import { useUpdateBookingStatus } from '../../hooks/mutations/useBookingMutations';
import BookingCard2 from '../../components/booking/BookingCard2';
import BookingInvoiceModal from '../../components/booking/BookingInvoiceModal';
import WalkInBookingModal from '../../components/owner/WalkInBookingModal';
import OwnerBookingToolbar from '../../components/owner/OwnerBookingToolbar';
import { TabUnderline } from '../../components/ui/AnimatedTabs';
import { useOwnerBookingFilterSort } from '../../hooks/useOwnerBookingFilterSort';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage } from '../../types';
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
  const { toast } = useToast();
  const { data: bookingsData, isLoading } = useOwnerBookings();
  const updateStatusMutation = useUpdateBookingStatus();
  const [filterStatus, setFilterStatus] = useState<string>('ALL');
  const [cancellingBookingId, setCancellingBookingId] = useState<string | null>(null);
  const [cancelReason, setCancelReason] = useState<string>('');
  const [invoiceBookingId, setInvoiceBookingId] = useState<string | null>(null);
  const [showWalkInModal, setShowWalkInModal] = useState(false);

  const statusPredicate = useCallback(
    (b: BookingDto) => {
      const isFixed = Boolean(b.monthlyContractId) || (b.bookingType || '').toUpperCase() === 'FIXED';
      if (filterStatus === 'DAILY') {
        return !isFixed && b.status === 'PENDING';
      }
      if (filterStatus === 'FIXED') {
        return isFixed;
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

  const handleConfirm = (id: string) => {
    updateStatusMutation.mutate(
      { bookingId: id, status: 'CONFIRMED' },
      {
        onSuccess: () => toast.success('Đã duyệt đơn đặt sân thành công!'),
        onError: (err) => toast.error(getApiErrorMessage(err)),
      },
    );
  };

  const handleSubmitCancel = (e: React.FormEvent) => {
    e.preventDefault();
    if (!cancellingBookingId) return;
    if (!cancelReason.trim()) {
      toast.warning('Vui lòng nhập lý do hủy đơn đặt sân!');
      return;
    }
    updateStatusMutation.mutate(
      { bookingId: cancellingBookingId, status: 'CANCELLED', cancelReason: cancelReason.trim() },
      {
        onSuccess: () => {
          toast.success('Đã hủy đơn và trả lại khung giờ trống.');
          setCancellingBookingId(null);
          setCancelReason('');
        },
        onError: (err) => toast.error(getApiErrorMessage(err)),
      },
    );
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

          <div className="owner-walkin-action-bar">
            <button
              type="button"
              className="owner-walkin-create-btn"
              onClick={() => setShowWalkInModal(true)}
            >
              <Plus size={16} /> Tạo đơn khách vãng lai
            </button>
          </div>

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
              const isCancelled = b.status === 'CANCELLED';

              return (
                <BookingCard2
                  key={b.id}
                  booking={{
                    id: b.id,
                    customerName: b.customerName || b.bookerName || 'Khách vãng lai',
                    customerPhone: b.customerPhone || b.bookerPhone || undefined,
                    courtName: b.courtName,
                    startTime: b.startTime,
                    endTime: b.endTime,
                    bookingType: b.monthlyContractId ? 'FIXED' : (b.bookingType || 'DAILY'),
                    paymentStatus: isConfirmed ? 'PAID' : 'UNPAID',
                    isExpiringSoon: false,
                    orderNumber: b.orderNumber,
                    status: b.status,
                    receiptUrl: b.receiptUrl,
                    cancelReason: b.cancelReason,
                  }}
                  index={idx}
                  onConfirm={isPending ? handleConfirm : undefined}
                  onCancel={!isCancelled ? (id) => { setCancellingBookingId(id); setCancelReason(''); } : undefined}
                  onViewInvoice={(id) => setInvoiceBookingId(id)}
                  isConfirming={updateStatusMutation.isPending}
                />
              );
            })}
          </div>
        )}

        {cancellingBookingId && (
          <div className="owner-cancel-modal-overlay" role="dialog" aria-modal="true">
            <form className="owner-cancel-modal-box" onSubmit={handleSubmitCancel}>
              <h3 className="owner-cancel-modal-title">Hủy đơn đặt sân</h3>
              <p className="owner-cancel-modal-desc">
                Khung giờ sẽ được mở lại cho khách khác đặt. Lý do hủy sẽ hiển thị trong lịch sử đơn của khách.
              </p>
              <textarea
                rows={3}
                className="owner-cancel-modal-textarea"
                placeholder="Nhập lý do hủy đơn (bắt buộc)..."
                value={cancelReason}
                onChange={(e) => setCancelReason(e.target.value)}
                required
              />
              <div className="owner-cancel-modal-actions">
                <button
                  type="button"
                  className="owner-cancel-modal-close"
                  onClick={() => setCancellingBookingId(null)}
                >
                  Đóng
                </button>
                <button
                  type="submit"
                  className="owner-cancel-modal-submit"
                  disabled={updateStatusMutation.isPending}
                >
                  {updateStatusMutation.isPending ? 'Đang hủy...' : 'Xác nhận hủy đơn'}
                </button>
              </div>
            </form>
          </div>
        )}

        <BookingInvoiceModal
          bookingId={invoiceBookingId}
          onClose={() => setInvoiceBookingId(null)}
        />
        <WalkInBookingModal
          open={showWalkInModal}
          onClose={() => setShowWalkInModal(false)}
        />
      </div>
    </OwnerLayout>
  );
}
