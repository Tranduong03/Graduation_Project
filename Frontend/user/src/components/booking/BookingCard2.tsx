import StatusRibbon from '../ui/StatusRibbon';
import { formatDateShort, formatTimeShort } from '../../utils/time';
import './BookingCard2.css';

export interface BookingCard2Props {
  booking: {
    id: string;
    customerName: string;
    customerPhone?: string;
    courtName: string;
    startTime: string;
    endTime: string;
    bookingType: 'DAILY' | 'FIXED' | string;
    paymentStatus: 'PAID' | 'UNPAID' | string;
    isExpiringSoon?: boolean;
    orderNumber?: number;
    status?: string;
    receiptUrl?: string | null;
    cancelReason?: string | null;
  };
  index: number;
  onConfirm?: (bookingId: string) => void;
  onCancel?: (bookingId: string) => void;
  onViewInvoice?: (bookingId: string) => void;
  isConfirming?: boolean;
}

export default function BookingCard2({
  booking,
  index,
  onConfirm,
  onCancel,
  onViewInvoice,
  isConfirming = false,
}: BookingCard2Props) {
  const detailStr = `${booking.courtName}: ${formatTimeShort(booking.startTime)} - ${formatTimeShort(booking.endTime)} | Ngày ${formatDateShort(booking.startTime)}`;

  const isFixed = booking.bookingType?.toUpperCase() === 'FIXED';
  const typeText = isFixed ? 'Đơn cố định' : 'Đơn ngày';

  const isPaid = booking.paymentStatus?.toUpperCase() === 'PAID';
  const paymentText = isPaid ? 'Đã xác nhận' : 'Chờ duyệt bill';

  const buttonText = isConfirming ? 'ĐANG DUYỆT...' : 'XÁC NHẬN';

  return (
    <div className="booking-card2-container">
      <div className="booking-card2-ribbon-container">
        <StatusRibbon variant={isFixed ? 'fixed' : 'daily'}>{typeText}</StatusRibbon>
        <StatusRibbon variant={isPaid ? 'paid' : 'unpaid'}>{paymentText}</StatusRibbon>
        {booking.status === 'CANCELLED' && (
          <StatusRibbon variant="cancelled">Đơn hủy</StatusRibbon>
        )}
      </div>

      <div className="booking-card2-content-row">
        <div className="booking-card2-info-col">
          <h3 className="booking-card2-customer-name">
            {booking.customerName}
            {booking.customerPhone ? ` (${booking.customerPhone})` : ''}
          </h3>

          <div className="booking-card2-info-item">
            <span>Mã đơn:</span> #{booking.orderNumber || index}
          </div>

          <div className="booking-card2-info-item">
            <span>Chi tiết:</span> {detailStr}
          </div>

          {booking.receiptUrl && (
            <div className="booking-card2-info-item">
              <span>Bill CK:</span>{' '}
              <a
                href={booking.receiptUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="booking-card2-receipt-link"
              >
                Xem ảnh chuyển khoản
              </a>
            </div>
          )}

          {booking.status === 'CANCELLED' && booking.cancelReason && (
            <div className="booking-card2-cancel-note">
              Lý do hủy: {booking.cancelReason}
            </div>
          )}
        </div>

        <div className="booking-card2-action-col">
          {onConfirm && (
            <button
              type="button"
              onClick={() => onConfirm(booking.id)}
              disabled={isConfirming}
              className="booking-card2-btn-confirm"
            >
              {buttonText}
            </button>
          )}
          {onCancel && (
            <button
              type="button"
              onClick={() => onCancel(booking.id)}
              disabled={isConfirming}
              className="booking-card2-btn-cancel"
            >
              HỦY ĐƠN
            </button>
          )}
          {onViewInvoice && (
            <button
              type="button"
              onClick={() => onViewInvoice(booking.id)}
              className="booking-card2-btn-invoice"
            >
              XUẤT BILL
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
