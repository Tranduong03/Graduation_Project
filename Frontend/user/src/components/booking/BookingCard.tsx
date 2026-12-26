import { Link } from 'react-router-dom';
import { Ban, CheckCircle2, Clock, Flag, ReceiptText } from 'lucide-react';
import type { BookingDto } from '../../types/booking';
import { formatDateShort, formatTimeShort } from '../../utils/time';
import './BookingCard.css';

export type BookingCardItem = Pick<
  BookingDto,
  | 'id'
  | 'venueId'
  | 'venueName'
  | 'courtId'
  | 'courtName'
  | 'startTime'
  | 'endTime'
  | 'totalPrice'
  | 'status'
  | 'createdAt'
  | 'cancelReason'
  | 'customerName'
  | 'monthlyContractId'
  | 'createdByOwnerId'
> & {
  venueAddress?: string;
};

interface BookingCardProps {
  booking: BookingCardItem;
  onPayNow: (bookingId: string) => void;
  onCreateMatch: (booking: BookingCardItem) => void;
  onReview: (booking: BookingCardItem) => void;
  onCancelClick?: (booking: BookingCardItem) => void;
  onViewInvoice?: (bookingId: string) => void;
  isPaying: boolean;
}

export default function BookingCard({
  booking,
  onPayNow,
  onCreateMatch,
  onReview,
  onCancelClick,
  onViewInvoice,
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
      case 'HOLDING':
        return {
          text: 'Chờ tải bill',
          color: '#f59e0b',
          bgCircle: '#f59e0b',
          icon: <Clock size={14} color="#ffffff" />
        };
      case 'PENDING':
      default:
        return {
          text: 'Chờ chủ sân duyệt',
          color: '#3b82f6',
          bgCircle: '#3b82f6',
          icon: <Clock size={14} color="#ffffff" />
        };
    }
  };

  const statusCfg = getStatusConfig(booking.status);
  const detailStr = `${booking.courtName}: ${formatTimeShort(booking.startTime)} - ${formatTimeShort(booking.endTime)} | Ngày ${formatDateShort(booking.startTime)}`;
  const isFixed = Boolean(booking.monthlyContractId);

  return (
    <div className="booking-item-card">
      {/* 3D Ribbon */}
      <div className="booking-card-ribbon">
        {isFixed ? 'Đơn cố định' : booking.createdByOwnerId ? 'Đơn sân tạo' : 'Đơn ngày'}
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
        {booking.customerName && (
          <div className="booking-card-detail-line">
            Tên trên bill sân: <span className="bold">{booking.customerName}</span>
          </div>
        )}
        {booking.status === 'CANCELLED' && booking.cancelReason && (
          <div className="booking-card-cancel-reason">
            Lý do hủy: <span>{booking.cancelReason}</span>
          </div>
        )}
      </div>

      <div className="booking-card-footer">
        <div className="booking-card-actions">
          <div className="booking-card-action-group">
            {booking.status === 'HOLDING' && (
              <button
                type="button"
                className="booking-card-btn booking-btn-pay"
                disabled={isPaying}
                onClick={() => onPayNow(booking.id)}
              >
                {isPaying ? 'Đang mở...' : 'Thanh toán & up bill'}
              </button>
            )}
            {(booking.status === 'CONFIRMED' || booking.status === 'PENDING') && (
              <button
                type="button"
                className="booking-card-btn booking-btn-match"
                onClick={() => onCreateMatch(booking)}
              >
                Tạo kèo
              </button>
            )}
            {booking.status === 'CONFIRMED' && (
              <button
                type="button"
                className="booking-card-btn booking-btn-review"
                onClick={() => onReview(booking)}
              >
                Đánh giá
              </button>
            )}
            {(booking.status === 'HOLDING' || booking.status === 'PENDING' || booking.status === 'CONFIRMED') && onCancelClick && (
              <button
                type="button"
                className="booking-card-btn booking-btn-cancel"
                onClick={() => onCancelClick(booking)}
              >
                Hủy đặt lịch
              </button>
            )}
            {booking.status === 'CANCELLED' && (
              <Link
                to={`/feedback?venueId=${booking.venueId}&bookingId=${booking.id}&category=UNFAIR_CANCEL`}
                className="booking-card-btn booking-btn-report"
              >
                <Flag size={13} /> Khiếu nại hủy đơn
              </Link>
            )}
            {onViewInvoice && (
              <button
                type="button"
                className="booking-card-btn booking-btn-invoice"
                onClick={() => onViewInvoice(booking.id)}
              >
                <ReceiptText size={13} /> Xem Bill
              </button>
            )}
          </div>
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
