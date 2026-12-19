import { Link } from 'react-router-dom';
import { Ban, CheckCircle2, Clock } from 'lucide-react';
import type { BookingDto } from '../../types/booking';
import { formatDateShort, formatTimeShort } from '../../utils/time';
import './BookingCard.css';

export type BookingCardItem = Pick<
  BookingDto,
  'id' | 'venueId' | 'venueName' | 'courtId' | 'courtName' | 'startTime' | 'endTime' | 'totalPrice' | 'status' | 'createdAt'
> & {
  venueAddress?: string;
};

interface BookingCardProps {
  booking: BookingCardItem;
  onPayNow: (bookingId: string) => void;
  onCreateMatch: (booking: BookingCardItem) => void;
  onReview: (booking: BookingCardItem) => void;
  isPaying: boolean;
}

export default function BookingCard({
  booking,
  onPayNow,
  onCreateMatch,
  onReview,
  isPaying
}: BookingCardProps) {

  const getStatusConfig = (status: string) => {
    switch (status) {
      case 'CONFIRMED':
        return {
          text: 'Đã xác nhận',
          color: '#10b981',
          bgCircle: '#10b981',
          icon: <CheckCircle2 size={14} color="#ffffff" />
        };
      case 'CANCELLED':
        return {
          text: 'Đã hủy',
          color: '#e07242',
          bgCircle: '#e07242',
          icon: <Ban size={14} color="#ffffff" />
        };
      case 'PENDING':
      default:
        return {
          text: 'Chờ thanh toán',
          color: '#3b82f6',
          bgCircle: '#3b82f6',
          icon: <Clock size={14} color="#ffffff" />
        };
    }
  };

  const statusCfg = getStatusConfig(booking.status);
  const detailStr = `${booking.courtName}: ${formatTimeShort(booking.startTime)} - ${formatTimeShort(booking.endTime)} | Ngày ${formatDateShort(booking.startTime)}`;

  return (
    <div className="booking-item-card">
      {/* 3D Ribbon */}
      <div className="booking-card-ribbon">
        Đơn ngày
      </div>

      <div className="booking-card-main-header">
        <h3 className="booking-card-venue-title">
          <Link to={`/venue/${booking.venueId}`} className="booking-card-venue-link">
            {booking.venueName}
          </Link>
        </h3>

        <div className="booking-card-status-wrapper">
          <span className="booking-card-status-text" style={{ color: statusCfg.color }}>
            {statusCfg.text}
          </span>
          <div className="booking-card-status-icon-circle" style={{ backgroundColor: statusCfg.bgCircle }}>
            {statusCfg.icon}
          </div>
        </div>
      </div>

      <div className="booking-card-body-details">
        <div className="booking-card-detail-line">
          Chi tiết: <span className="bold">{detailStr}</span>
        </div>
        <div className="booking-card-detail-line">
          Địa chỉ: <span className="bold">{booking.venueAddress || 'Chưa cập nhật'}</span>
        </div>
      </div>

      <div className="booking-card-footer">
        <div className="booking-card-actions">
          {booking.status === 'PENDING' && (
            <button
              type="button"
              className="booking-card-btn booking-btn-pay"
              disabled={isPaying}
              onClick={() => onPayNow(booking.id)}
            >
              {isPaying ? 'Đang tạo link...' : 'Thanh toán ngay'}
            </button>
          )}
          {booking.status === 'CONFIRMED' && (
            <div className="booking-card-action-group">
              <button
                type="button"
                className="booking-card-btn booking-btn-match"
                onClick={() => onCreateMatch(booking)}
              >
                Tạo kèo
              </button>
              <button
                type="button"
                className="booking-card-btn booking-btn-review"
                onClick={() => onReview(booking)}
              >
                Đánh giá
              </button>
            </div>
          )}
        </div>

        <div className="booking-card-price-container">
          <span className="booking-card-price-label">Tổng tiền</span>
          <span className="booking-card-price-value">
            {new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(booking.totalPrice || 0)}
          </span>
        </div>
      </div>
    </div>
  );
}
