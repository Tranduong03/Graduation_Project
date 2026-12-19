import StatusRibbon from '../ui/StatusRibbon';
import { formatDateShort, formatTimeShort } from '../../utils/time';
import './BookingCard2.css';

export interface BookingCard2Props {
  booking: {
    id: string;
    customerName: string;
    courtName: string;
    startTime: string;
    endTime: string;
    bookingType: 'DAILY' | 'FIXED' | string;
    paymentStatus: 'PAID' | 'UNPAID' | string;
    isExpiringSoon?: boolean;
    orderNumber?: number;
    status?: string;
  };
  index: number;
  onConfirm?: (bookingId: string) => void;
  isConfirming?: boolean;
}

export default function BookingCard2({
  booking,
  index,
  onConfirm,
  isConfirming = false,
}: BookingCard2Props) {
  const detailStr = `${booking.courtName}: ${formatTimeShort(booking.startTime)} - ${formatTimeShort(booking.endTime)} | Ngày ${formatDateShort(booking.startTime)}`;

  const isFixed = booking.bookingType?.toUpperCase() === 'FIXED';
  const typeText = isFixed ? 'Đơn cố định' : 'Đơn ngày';

  const isPaid = booking.paymentStatus?.toUpperCase() === 'PAID';
  const paymentText = isPaid ? 'Đã xác nhận' : 'Chưa thanh toán';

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
          <h3 className="booking-card2-customer-name">{booking.customerName}</h3>

          <div className="booking-card2-info-item">
            <span>Mã đơn:</span> #{booking.orderNumber || index}
          </div>

          <div className="booking-card2-info-item">
            <span>Chi tiết:</span> {detailStr}
          </div>
        </div>

        {onConfirm && (
          <div className="booking-card2-action-col">
            <button
              type="button"
              onClick={() => onConfirm(booking.id)}
              disabled={isConfirming}
              className="booking-card2-btn-confirm"
            >
              {buttonText}
            </button>
          </div>
        )}
      </div>
    </div>
  );
}
