import { useState, type KeyboardEvent } from 'react';
import { Check, Clock, Star, Wallet } from 'lucide-react';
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
  | 'discountAmount'
  | 'status'
  | 'createdAt'
  | 'cancelReason'
  | 'customerName'
  | 'customerPhone'
  | 'bookerName'
  | 'bookerPhone'
  | 'note'
  | 'receiptUrl'
  | 'orderNumber'
  | 'hasMatch'
  | 'monthlyContractId'
  | 'createdByOwnerId'
> & {
  venueAddress?: string;
};

interface BookingCardProps {
  booking: BookingCardItem;
  onCardClick: (booking: BookingCardItem) => void;
}

const getVietnameseWeekday = (timeStr: string): string => {
  const date = new Date(timeStr);
  if (Number.isNaN(date.getTime())) return '';
  const day = date.getDay();
  return day === 0 ? 'Chủ nhật' : `Thứ ${day + 1}`;
};

const getMonthYearLabel = (timeStr: string): string => {
  const date = new Date(timeStr);
  if (Number.isNaN(date.getTime())) return '';
  const month = String(date.getMonth() + 1).padStart(2, '0');
  return `Tháng ${month}/${date.getFullYear()}`;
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

export default function BookingCard({ booking, onCardClick }: BookingCardProps) {
  const [nowMs] = useState(() => Date.now());
  const isFixed = Boolean(booking.monthlyContractId);
  const endMs = new Date(booking.endTime).getTime();
  const isPastConfirmed =
    booking.status === 'CONFIRMED' && !Number.isNaN(endMs) && endMs < nowMs;

  const getStatusConfig = () => {
    if (booking.status === 'COMPLETED' || isPastConfirmed) {
      return {
        text: 'Hoàn thành',
        badgeClass: 'status-completed',
        icon: <Star size={14} fill="#ffffff" color="#ffffff" />,
      };
    }

    switch (booking.status) {
      case 'CONFIRMED':
        return {
          text: 'Đã xác nhận',
          badgeClass: 'status-confirmed',
          icon: <Check size={15} strokeWidth={2.75} color="#ffffff" />,
        };
      case 'CANCELLED':
        return {
          text: isTimeoutCancelReason(booking.cancelReason)
            ? 'Hủy do quá giờ thanh toán'
            : 'Đã hủy',
          badgeClass: 'status-cancelled',
          icon: <Wallet size={14} color="#ffffff" />,
        };
      case 'HOLDING':
        return {
          text: 'Chờ tải bill',
          badgeClass: 'status-holding',
          icon: <Clock size={14} color="#ffffff" />,
        };
      case 'PENDING':
      default:
        return {
          text: 'Chờ chủ sân duyệt',
          badgeClass: 'status-pending',
          icon: <Clock size={14} color="#ffffff" />,
        };
    }
  };

  const statusCfg = getStatusConfig();
  const timeRangeStr = `${formatTimeShort(booking.startTime)} - ${formatTimeShort(booking.endTime)}`;
  const dateStr = formatDateShort(booking.startTime);
  const detailStr = `${booking.courtName}: ${timeRangeStr} | Ngày ${dateStr}`;
  const fixedTimeParts = [
    timeRangeStr,
    getVietnameseWeekday(booking.startTime),
    getMonthYearLabel(booking.startTime),
  ].filter(Boolean);

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      onCardClick(booking);
    }
  };

  return (
    <div
      role="button"
      tabIndex={0}
      className="booking-item-card"
      onClick={() => onCardClick(booking)}
      onKeyDown={handleKeyDown}
      aria-label={`Xem chi tiết đặt lịch tại ${booking.venueName}`}
    >
      <div className={`booking-card-ribbon ${isFixed ? 'ribbon-fixed' : 'ribbon-daily'}`}>
        {isFixed ? 'Đơn cố định' : 'Đơn ngày'}
      </div>

      <div className="booking-card-main-header">
        <h3 className="booking-card-venue-title">{booking.venueName}</h3>

        <div className="booking-card-status-wrapper">
          <span className="booking-card-status-text">{statusCfg.text}</span>
          <span className={`booking-card-status-icon-circle ${statusCfg.badgeClass}`} aria-hidden="true">
            {statusCfg.icon}
          </span>
        </div>
      </div>

      <div className="booking-card-body-details">
        {isFixed ? (
          <>
            <div className="booking-card-detail-line">
              Sân: <span className="bold">{booking.courtName}</span>
            </div>
            <div className="booking-card-detail-line">
              Thời gian: <span className="bold">{fixedTimeParts.join(' | ')}</span>
            </div>
          </>
        ) : (
          <div className="booking-card-detail-line">
            Chi tiết: <span className="bold">{detailStr}</span>
          </div>
        )}
        <div className="booking-card-detail-line">
          Địa chỉ: <span className="bold">{booking.venueAddress || 'Chưa cập nhật'}</span>
        </div>
      </div>
    </div>
  );
}
