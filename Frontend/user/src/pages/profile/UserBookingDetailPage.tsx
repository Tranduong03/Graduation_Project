import { useState, type FormEvent } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import {
  ChevronLeft,
  ClipboardList,
  CreditCard,
  ExternalLink,
  Flag,
  MessageSquare,
  Phone,
  ReceiptText,
  ShoppingBag,
  Star,
  User,
  Users,
  X,
} from 'lucide-react';
import { bookingService } from '../../services/bookingService';
import { useCreateReview } from '../../hooks/mutations/useReviewMutations';
import { queryKeys } from '../../hooks/queryKeys';
import { useToast } from '../../context/ToastContext';
import CancelBookingNoticeModal from '../../components/booking/CancelBookingNoticeModal';
import BookingInvoiceModal from '../../components/booking/BookingInvoiceModal';
import { formatDateShort } from '../../utils/time';
import { getApiErrorMessage, type BookingInvoiceDto } from '../../types';
import type { BookingCardItem } from '../../components/booking/BookingCard';
import styles from './UserBookingDetailPage.module.css';

type DetailTab = 'info' | 'services' | 'team';

interface LocationState {
  booking?: BookingCardItem;
}

const formatAmount = (amount: number): string =>
  new Intl.NumberFormat('vi-VN').format(Math.round(amount || 0));

const formatTimePadded = (timeStr: string): string => {
  const date = new Date(timeStr);
  if (Number.isNaN(date.getTime())) return timeStr;
  const hours = String(date.getHours()).padStart(2, '0');
  const minutes = String(date.getMinutes()).padStart(2, '0');
  return `${hours}h${minutes}`;
};

const formatDurationVi = (startTime: string, endTime: string): string => {
  const start = new Date(startTime).getTime();
  const end = new Date(endTime).getTime();
  if (Number.isNaN(start) || Number.isNaN(end) || end <= start) return '—';
  const totalMinutes = Math.round((end - start) / 60000);
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;
  if (hours === 0) return `${minutes}p`;
  if (minutes === 0) return `${hours}h`;
  return `${hours}h${String(minutes).padStart(2, '0')}p`;
};

const isTimeoutCancelReason = (reason?: string | null): boolean => {
  if (!reason) return false;
  const normalized = reason.toLowerCase();
  return (
    normalized.includes('quá giờ') ||
    normalized.includes('hết hạn') ||
    normalized.includes('timeout') ||
    normalized.includes('expired')
  );
};

const getStatusDisplayLabel = (
  status: string,
  endTime: string,
  nowMs: number,
  cancelReason?: string | null,
): string => {
  const endMs = new Date(endTime).getTime();
  if (status === 'COMPLETED' || (status === 'CONFIRMED' && !Number.isNaN(endMs) && endMs < nowMs)) {
    return 'Hoàn thành';
  }
  switch (status) {
    case 'CONFIRMED':
      return 'Đã xác nhận';
    case 'PENDING':
      return 'Chờ chủ sân duyệt';
    case 'HOLDING':
      return 'Chờ tải bill thanh toán';
    case 'CANCELLED':
      return isTimeoutCancelReason(cancelReason) ? 'Hủy do quá giờ thanh toán' : 'Đã hủy';
    default:
      return status;
  }
};

const getPaymentStatusLabel = (status: string, receiptUrl?: string | null): string => {
  switch (status) {
    case 'CONFIRMED':
    case 'COMPLETED':
      return 'Đã thanh toán';
    case 'PENDING':
      return receiptUrl ? 'Chờ duyệt thanh toán' : 'Chờ xác nhận';
    case 'HOLDING':
    case 'CANCELLED':
    default:
      return receiptUrl ? 'Đã gửi ảnh chuyển khoản' : 'Chưa thanh toán';
  }
};

const getInitials = (name?: string | null): string => {
  if (!name) return '';
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
};

const buildFallbackInvoice = (booking: BookingCardItem): BookingInvoiceDto => ({
  bookingId: booking.id,
  orderNumber: booking.orderNumber ?? 0,
  venueId: booking.venueId,
  venueName: booking.venueName,
  venueAddress: booking.venueAddress || '',
  venuePhone: null,
  courtId: booking.courtId,
  courtName: booking.courtName,
  sportType: undefined,
  startTime: booking.startTime,
  endTime: booking.endTime,
  customerName: booking.customerName || booking.bookerName || 'Khách hàng',
  customerPhone: booking.customerPhone || booking.bookerPhone || '',
  customerAvatarUrl: null,
  note: booking.note ?? null,
  status: booking.status,
  cancelReason: booking.cancelReason ?? null,
  receiptUrl: booking.receiptUrl ?? null,
  monthlyContractId: booking.monthlyContractId ?? null,
  createdByOwner: Boolean(booking.createdByOwnerId),
  hasMatch: booking.hasMatch,
  matchId: null,
  basePrice: (booking.totalPrice || 0) + (booking.discountAmount || 0),
  discountAmount: booking.discountAmount || 0,
  courtAmount: booking.totalPrice || 0,
  posItems: [],
  posAmount: 0,
  grandTotal: booking.totalPrice || 0,
  createdAt: booking.createdAt,
});

export default function UserBookingDetailPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const queryClient = useQueryClient();
  const { toast } = useToast();
  const createReviewMutation = useCreateReview();

  const routeState = (location.state as LocationState | null) ?? null;
  const fallbackBooking = routeState?.booking;
  const bookingId = searchParams.get('bookingId') || fallbackBooking?.id || '';

  const [nowMs] = useState(() => Date.now());
  const [activeTab, setActiveTab] = useState<DetailTab>('info');
  const [showCancelNotice, setShowCancelNotice] = useState(false);
  const [isCancellingHold, setIsCancellingHold] = useState(false);
  const [showInvoiceModal, setShowInvoiceModal] = useState(false);
  const [showReviewModal, setShowReviewModal] = useState(false);
  const [reviewRating, setReviewRating] = useState(5);
  const [reviewComment, setReviewComment] = useState('');

  const {
    data: invoiceData,
    isLoading,
    isError,
    refetch,
  } = useQuery({
    queryKey: ['booking-invoice', bookingId],
    queryFn: () => bookingService.getBookingInvoice(bookingId),
    enabled: Boolean(bookingId),
  });

  const detail: BookingInvoiceDto | null =
    invoiceData ?? (fallbackBooking ? buildFallbackInvoice(fallbackBooking) : null);

  const handleBack = () => {
    if (window.history.length > 1) {
      navigate(-1);
      return;
    }
    navigate('/reservedBooking', { replace: true });
  };

  const handleChatClick = () => {
    toast.info('Tính năng đang phát triển');
  };

  const handleCancelClick = async () => {
    if (!detail) return;
    const canSelfCancel =
      detail.status === 'HOLDING' && !detail.createdByOwner && !detail.monthlyContractId;

    if (!canSelfCancel) {
      setShowCancelNotice(true);
      return;
    }

    setIsCancellingHold(true);
    try {
      await bookingService.cancelBooking(detail.bookingId);
      toast.success('Đã hủy giữ chỗ đơn đặt sân.');
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: queryKeys.myBookings }),
        queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailabilityAll }),
        refetch(),
      ]);
    } catch (error: unknown) {
      toast.error(getApiErrorMessage(error));
    } finally {
      setIsCancellingHold(false);
    }
  };

  const handleReviewSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (!detail) return;
    try {
      await createReviewMutation.mutateAsync({
        bookingId: detail.bookingId,
        rating: reviewRating,
        comment: reviewComment.trim(),
      });
      toast.success('Gửi đánh giá thành công! Cảm ơn nhận xét của bạn.');
      setShowReviewModal(false);
      setReviewComment('');
      setReviewRating(5);
    } catch (error: unknown) {
      toast.error('Lỗi gửi đánh giá: ' + getApiErrorMessage(error));
    }
  };

  const endMs = detail ? new Date(detail.endTime).getTime() : NaN;
  const isPastBooking = !Number.isNaN(endMs) && endMs < nowMs;
  const canCreateMatch =
    Boolean(detail) &&
    !detail?.hasMatch &&
    (detail?.status === 'CONFIRMED' || detail?.status === 'PENDING') &&
    !isPastBooking;
  const canReview =
    Boolean(detail) && (detail?.status === 'CONFIRMED' || detail?.status === 'COMPLETED');
  const canCancelAction =
    Boolean(detail) &&
    (detail?.status === 'HOLDING' ||
      detail?.status === 'PENDING' ||
      (detail?.status === 'CONFIRMED' && !isPastBooking));

  const customerInitials = getInitials(detail?.customerName);
  const orderCode = detail
    ? detail.orderNumber > 0
      ? `#${detail.orderNumber}`
      : `#${detail.bookingId.slice(0, 8)}`
    : '';

  return (
    <div className={styles.page}>
      <div className={styles.shell}>
        <header className={styles.header}>
          <div className={styles.headerBar}>
            <button
              type="button"
              className={styles.backBtn}
              onClick={handleBack}
              aria-label="Quay lại danh sách đặt lịch"
            >
              <ChevronLeft size={26} />
            </button>
            <h1 className={styles.headerTitle}>Chi tiết đặt lịch</h1>
            <span className={styles.headerSpacer} aria-hidden="true" />
          </div>

          <nav className={styles.tabBar} role="tablist" aria-label="Chi tiết đặt lịch">
            <button
              type="button"
              role="tab"
              aria-selected={activeTab === 'info'}
              className={`${styles.tabBtn} ${activeTab === 'info' ? styles.tabBtnActive : ''}`}
              onClick={() => setActiveTab('info')}
            >
              Thông tin
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={activeTab === 'services'}
              className={`${styles.tabBtn} ${activeTab === 'services' ? styles.tabBtnActive : ''}`}
              onClick={() => setActiveTab('services')}
            >
              Dịch vụ
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={activeTab === 'team'}
              className={`${styles.tabBtn} ${activeTab === 'team' ? styles.tabBtnActive : ''}`}
              onClick={() => setActiveTab('team')}
            >
              Đội nhóm
            </button>
          </nav>
        </header>

        {!bookingId ? (
          <div className={styles.stateBox}>
            <p className={styles.emptyTitle}>Không tìm thấy mã đặt lịch</p>
            <button
              type="button"
              className={`${styles.actionBtn} ${styles.actionBtnPrimary}`}
              onClick={() => navigate('/reservedBooking', { replace: true })}
            >
              Quay lại danh sách đặt lịch
            </button>
          </div>
        ) : !detail && isLoading ? (
          <div className={styles.stateBox}>
            <p className={styles.emptyDesc}>Đang tải chi tiết đặt lịch...</p>
          </div>
        ) : !detail && isError ? (
          <div className={styles.stateBox}>
            <p className={styles.emptyTitle}>Không thể tải chi tiết đặt lịch</p>
            <p className={styles.emptyDesc}>Vui lòng kiểm tra kết nối mạng và thử lại.</p>
            <button
              type="button"
              className={`${styles.actionBtn} ${styles.actionBtnPrimary}`}
              onClick={() => void refetch()}
            >
              Thử lại
            </button>
          </div>
        ) : detail ? (
          <main className={styles.content}>
            {activeTab === 'info' && (
              <>
                {/* Card 1: Customer Summary */}
                <section className={`${styles.card} ${styles.customerCard}`}>
                  <div className={styles.avatarWrap}>
                    {detail.customerAvatarUrl ? (
                      <img
                        src={detail.customerAvatarUrl}
                        alt={detail.customerName}
                        className={styles.avatarImg}
                      />
                    ) : customerInitials ? (
                      <span className={styles.avatarInitials}>{customerInitials}</span>
                    ) : (
                      <User size={34} color="#ffffff" />
                    )}
                  </div>

                  <div className={styles.customerInfo}>
                    <div className={styles.customerRow}>
                      KH: <strong>{detail.customerName || 'Khách hàng'}</strong>
                    </div>
                    <div className={styles.customerRow}>
                      Đối tượng: <strong>{detail.sportType || 'Thể thao'}</strong>
                    </div>
                    <div className={styles.customerRow}>
                      Số điện thoại: <strong>{detail.customerPhone || 'Chưa cập nhật'}</strong>
                    </div>
                  </div>
                </section>

                {/* Chat with venue button */}
                <button type="button" className={styles.chatBtn} onClick={handleChatClick}>
                  <MessageSquare size={18} />
                  <span>Chat với sân</span>
                </button>

                {/* Card 2: Booking Information */}
                <section className={styles.card}>
                  <div className={styles.sectionHeader}>
                    <ClipboardList size={20} />
                    <span>Thông tin</span>
                  </div>

                  <div className={styles.infoList}>
                    <div className={styles.infoRow}>
                      Mã lịch đặt: <span className={styles.highlightValue}>{orderCode}</span>
                    </div>

                    <div className={styles.infoRow}>
                      Trạng thái:{' '}
                      <span className={styles.highlightValue}>
                        {getStatusDisplayLabel(detail.status, detail.endTime, nowMs, detail.cancelReason)}
                      </span>
                    </div>

                    <div className={styles.infoRow}>
                      Tên CLB &amp; Hội nhóm: <strong>{detail.venueName}</strong>
                    </div>

                    <div className={styles.infoRow}>
                      Địa chỉ: <strong>{detail.venueAddress || 'Chưa cập nhật'}</strong>
                    </div>

                    <div className={`${styles.infoRow} ${styles.phoneRow}`}>
                      <span>
                        Số điện thoại: <strong>{detail.venuePhone || 'Chưa cập nhật'}</strong>
                      </span>
                      {detail.venuePhone && (
                        <a
                          href={`tel:${detail.venuePhone}`}
                          className={styles.phoneCallBtn}
                          aria-label={`Gọi cho ${detail.venueName}`}
                        >
                          <Phone size={20} />
                        </a>
                      )}
                    </div>

                    <div className={styles.infoRow}>
                      <div>
                        Ngày: <strong>{formatDateShort(detail.startTime)}</strong>
                      </div>
                      <div className={styles.slotSubline}>
                        - {detail.courtName}: {formatTimePadded(detail.startTime)} -{' '}
                        {formatTimePadded(detail.endTime)}
                      </div>
                    </div>

                    <div className={styles.infoRow}>
                      Tổng giờ: <strong>{formatDurationVi(detail.startTime, detail.endTime)}</strong>
                    </div>

                    <div className={styles.infoRow}>
                      Tổng giảm giá:{' '}
                      <span className={styles.moneyValue}>
                        {formatAmount(detail.discountAmount)}{' '}
                        <span className={styles.currencyUnit}>đ</span>
                      </span>
                    </div>

                    <div className={styles.infoRow}>
                      Tổng tiền:{' '}
                      <span className={styles.moneyValue}>
                        {formatAmount(detail.grandTotal)}{' '}
                        <span className={styles.currencyUnit}>đ</span>
                      </span>
                    </div>

                    <div className={styles.infoRow}>
                      Trạng thái thanh toán:{' '}
                      <span className={styles.highlightValue}>
                        {getPaymentStatusLabel(detail.status, detail.receiptUrl)}
                      </span>
                    </div>
                  </div>
                </section>

                {/* Card 3: Notes & Payment Receipt */}
                <section className={styles.card}>
                  <div className={styles.infoList}>
                    <div className={styles.infoRow}>
                      Khách hàng ghi chú:{' '}
                      {detail.note ? (
                        <strong>{detail.note}</strong>
                      ) : (
                        <span className={styles.emptyNote}>Không có</span>
                      )}
                    </div>

                    <div className={styles.infoRow}>
                      Chủ sân ghi chú:{' '}
                      {detail.cancelReason ? (
                        <strong>{detail.cancelReason}</strong>
                      ) : (
                        <span className={styles.emptyNote}>Không có</span>
                      )}
                    </div>

                    <div className={styles.infoRow}>
                      <div>Hình ảnh thanh toán:</div>
                      {detail.receiptUrl ? (
                        <div className={styles.receiptWrap}>
                          <a
                            href={detail.receiptUrl}
                            target="_blank"
                            rel="noopener noreferrer"
                            className={styles.receiptLink}
                          >
                            <img
                              src={detail.receiptUrl}
                              alt="Hình ảnh thanh toán chuyển khoản"
                              className={styles.receiptImg}
                            />
                          </a>
                        </div>
                      ) : (
                        <span className={styles.emptyNote}>Chưa có</span>
                      )}
                    </div>
                  </div>
                </section>

                {/* Mobile Actions preserving full V1 capabilities */}
                <section className={styles.actionsGrid} aria-label="Thao tác đơn đặt lịch">
                  {detail.status === 'HOLDING' && (
                    <button
                      type="button"
                      className={`${styles.actionBtn} ${styles.actionBtnPrimary}`}
                      onClick={() => navigate(`/booking-payment/${detail.bookingId}`)}
                    >
                      <CreditCard size={18} />
                      <span>Thanh toán &amp; tải bill</span>
                    </button>
                  )}

                  <div className={styles.actionRow}>
                    <button
                      type="button"
                      className={`${styles.actionBtn} ${styles.actionBtnSecondary}`}
                      onClick={() => setShowInvoiceModal(true)}
                    >
                      <ReceiptText size={17} />
                      <span>Xem / In hóa đơn</span>
                    </button>

                    {canReview && (
                      <button
                        type="button"
                        className={`${styles.actionBtn} ${styles.actionBtnPrimary}`}
                        onClick={() => setShowReviewModal(true)}
                      >
                        <Star size={17} />
                        <span>Đánh giá sân</span>
                      </button>
                    )}

                    {detail.status === 'CANCELLED' && (
                      <button
                        type="button"
                        className={`${styles.actionBtn} ${styles.actionBtnDanger}`}
                        onClick={() =>
                          navigate(
                            `/feedback?venueId=${encodeURIComponent(detail.venueId)}&bookingId=${encodeURIComponent(detail.bookingId)}&category=UNFAIR_CANCEL`,
                          )
                        }
                      >
                        <Flag size={16} />
                        <span>Khiếu nại hủy đơn</span>
                      </button>
                    )}

                    {canCancelAction && !canReview && (
                      <button
                        type="button"
                        className={`${styles.actionBtn} ${styles.actionBtnDanger}`}
                        disabled={isCancellingHold}
                        onClick={handleCancelClick}
                      >
                        <span>{isCancellingHold ? 'Đang hủy...' : 'Hủy đặt lịch'}</span>
                      </button>
                    )}
                  </div>

                  {canCancelAction && canReview && (
                    <button
                      type="button"
                      className={`${styles.actionBtn} ${styles.actionBtnDanger}`}
                      disabled={isCancellingHold}
                      onClick={handleCancelClick}
                    >
                      <span>{isCancellingHold ? 'Đang hủy...' : 'Hủy đặt lịch'}</span>
                    </button>
                  )}
                </section>
              </>
            )}

            {activeTab === 'services' && (
              <section className={styles.card}>
                <div className={styles.sectionHeader}>
                  <ShoppingBag size={20} />
                  <span>Dịch vụ &amp; Đồ uống tại sân</span>
                </div>

                {detail.posItems.length === 0 ? (
                  <div className={styles.emptyCard}>
                    <div className={styles.emptyIconWrap}>
                      <ShoppingBag size={24} />
                    </div>
                    <h2 className={styles.emptyTitle}>Chưa có dịch vụ đi kèm</h2>
                    <p className={styles.emptyDesc}>
                      Các dịch vụ như nước uống, thuê vợt, cầu hoặc bóng phát sinh tại sân sẽ được
                      cập nhật tại đây.
                    </p>
                  </div>
                ) : (
                  <>
                    <div className={styles.posList}>
                      {detail.posItems.map((item, idx) => (
                        <div key={`${item.posOrderId}-${idx}`} className={styles.posItemRow}>
                          <div className={styles.posItemMeta}>
                            <span className={styles.posItemName}>
                              {item.productName} × {item.quantity}
                            </span>
                            <span className={styles.posItemSub}>
                              Đơn giá: {formatAmount(item.unitPrice)} đ • {item.orderStatus}
                            </span>
                          </div>
                          <span className={styles.posItemTotal}>
                            {formatAmount(item.lineTotal)}{' '}
                            <span className={styles.currencyUnit}>đ</span>
                          </span>
                        </div>
                      ))}
                    </div>

                    <div className={styles.posSummaryRow}>
                      <span>Tổng tiền dịch vụ</span>
                      <span className={styles.highlightValue}>
                        {formatAmount(detail.posAmount)}{' '}
                        <span className={styles.currencyUnit}>đ</span>
                      </span>
                    </div>
                  </>
                )}
              </section>
            )}

            {activeTab === 'team' && (
              <section className={`${styles.card} ${styles.emptyCard}`}>
                <div className={styles.emptyIconWrap}>
                  <Users size={26} />
                </div>

                {detail.hasMatch && detail.matchId ? (
                  <>
                    <h2 className={styles.emptyTitle}>Đã liên kết kèo giao lưu</h2>
                    <p className={styles.emptyDesc}>
                      Lịch đặt sân này đã được gắn với một kèo đấu để tìm thành viên tham gia.
                    </p>
                    <button
                      type="button"
                      className={`${styles.actionBtn} ${styles.actionBtnPrimary}`}
                      onClick={() => navigate(`/matches/${detail.matchId}`)}
                    >
                      <ExternalLink size={17} />
                      <span>Xem chi tiết kèo đấu</span>
                    </button>
                  </>
                ) : canCreateMatch ? (
                  <>
                    <h2 className={styles.emptyTitle}>Chưa có đội nhóm cho lịch này</h2>
                    <p className={styles.emptyDesc}>
                      Tạo kèo giao lưu ngay từ lịch đặt sân để mời thêm người chơi cùng trình độ
                      tham gia.
                    </p>
                    <button
                      type="button"
                      className={`${styles.actionBtn} ${styles.actionBtnPrimary}`}
                      onClick={() =>
                        navigate(`/matches/create?bookingId=${encodeURIComponent(detail.bookingId)}`)
                      }
                    >
                      <Users size={17} />
                      <span>Tạo kèo từ lịch đặt này</span>
                    </button>
                  </>
                ) : (
                  <>
                    <h2 className={styles.emptyTitle}>Chưa có đội nhóm liên kết</h2>
                    <p className={styles.emptyDesc}>
                      Lịch đặt ở trạng thái hiện tại không thể tạo kèo mới. Bạn có thể tham gia các
                      kèo đang mở ở Sảnh Tìm Đối.
                    </p>
                    <button
                      type="button"
                      className={`${styles.actionBtn} ${styles.actionBtnSecondary}`}
                      onClick={() => navigate('/matches')}
                    >
                      <span>Xem sảnh tìm đối</span>
                    </button>
                  </>
                )}
              </section>
            )}
          </main>
        ) : null}
      </div>

      <CancelBookingNoticeModal
        open={showCancelNotice}
        onClose={() => setShowCancelNotice(false)}
      />

      <BookingInvoiceModal
        bookingId={showInvoiceModal ? bookingId : null}
        onClose={() => setShowInvoiceModal(false)}
      />

      {showReviewModal && detail && (
        <div className={styles.modalOverlay} role="dialog" aria-modal="true" aria-label="Đánh giá sân">
          <div className={styles.modalDialog}>
            <div className={styles.modalHeader}>
              <h2 className={styles.modalTitle}>Đánh giá sân</h2>
              <button
                type="button"
                className={styles.modalCloseBtn}
                onClick={() => setShowReviewModal(false)}
                aria-label="Đóng"
              >
                <X size={18} />
              </button>
            </div>
            <p className={styles.modalSubtitle}>
              Chia sẻ trải nghiệm của bạn tại {detail.venueName} nhé!
            </p>

            <form onSubmit={handleReviewSubmit}>
              <div className={styles.starsRow}>
                {[1, 2, 3, 4, 5].map((star) => (
                  <button
                    key={star}
                    type="button"
                    className={styles.starBtn}
                    onClick={() => setReviewRating(star)}
                    aria-label={`${star} sao`}
                  >
                    <Star
                      size={30}
                      fill={star <= reviewRating ? '#f59e0b' : 'transparent'}
                      color={star <= reviewRating ? '#f59e0b' : '#cbd5e1'}
                    />
                  </button>
                ))}
              </div>

              <label className={styles.reviewLabel} htmlFor="booking-review-comment">
                Nhận xét (không bắt buộc)
              </label>
              <textarea
                id="booking-review-comment"
                value={reviewComment}
                onChange={(e) => setReviewComment(e.target.value)}
                placeholder="Sân sạch đẹp, chủ sân nhiệt tình..."
                className={styles.reviewTextarea}
              />

              <div className={styles.modalActions}>
                <button
                  type="button"
                  className={styles.modalCancelBtn}
                  onClick={() => setShowReviewModal(false)}
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  disabled={createReviewMutation.isPending}
                  className={styles.modalSubmitBtn}
                >
                  {createReviewMutation.isPending ? 'Đang gửi...' : 'Gửi đánh giá'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
