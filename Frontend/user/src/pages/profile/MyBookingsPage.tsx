import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Calendar } from 'lucide-react';
import { useMyBookings } from '../../hooks/queries/useBookingQueries';
import { getAccessToken } from '../../utils/authSession';
import SubPageHeader from '../../components/common/SubPageHeader';
import BookingCard, { type BookingCardItem } from '../../components/booking/BookingCard';
import type { BookingDto } from '../../types';
import './profile.css';

export default function MyBookingsPage() {
  const navigate = useNavigate();
  const token = getAccessToken();
  const { data: bookingsData, isLoading: queryLoading } = useMyBookings();
  const bookings: BookingDto[] = token ? (bookingsData ?? []) : [];
  const isLoading = token ? queryLoading : false;

  const [showFilterDropdown, setShowFilterDropdown] = useState(false);
  const [dateFilter, setDateFilter] = useState<'all' | 'today' | 'month' | 'year'>('all');

  const filterOptions: { key: 'today' | 'month' | 'year' | 'all'; label: string }[] = [
    { key: 'today', label: 'Hôm nay' },
    { key: 'month', label: 'Tháng này' },
    { key: 'year', label: 'Năm nay' },
    { key: 'all', label: 'Xem tất cả' },
  ];

  const activeFilterLabel = filterOptions.find((f) => f.key === dateFilter)?.label ?? 'Xem tất cả';

  const now = new Date();
  const filteredBookings = bookings.filter((b) => {
    if (dateFilter === 'all') return true;
    const d = new Date(b.startTime);
    if (Number.isNaN(d.getTime())) return true;
    if (dateFilter === 'today') {
      return (
        d.getFullYear() === now.getFullYear() &&
        d.getMonth() === now.getMonth() &&
        d.getDate() === now.getDate()
      );
    }
    if (dateFilter === 'month') {
      return d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth();
    }
    return d.getFullYear() === now.getFullYear();
  });

  const handleOpenBookingDetail = (booking: BookingCardItem) => {
    navigate(`/uBookingDetails?bookingId=${encodeURIComponent(booking.id)}`, {
      state: { booking },
    });
  };

  return (
    <div className="profile-page-container">
      <SubPageHeader title="Danh sách đặt lịch" />

      <div className="profile-page-content">
        <div className="profile-filter-wrapper">
          <div className="profile-dropdown-container">
            <button
              type="button"
              onClick={() => setShowFilterDropdown(!showFilterDropdown)}
              className="profile-dropdown-btn"
            >
              <span className="profile-dropdown-label">{activeFilterLabel}</span>
              <Calendar size={18} color="#0f172a" />
            </button>

            {showFilterDropdown && (
              <div className="profile-dropdown-menu">
                {filterOptions.map((item) => (
                  <button
                    key={item.key}
                    type="button"
                    onClick={() => {
                      setDateFilter(item.key);
                      setShowFilterDropdown(false);
                    }}
                    className="profile-dropdown-item"
                  >
                    {item.label}
                  </button>
                ))}
              </div>
            )}
          </div>
        </div>

        {isLoading ? (
          <p className="profile-loading-text">Đang tải lịch sử đặt sân...</p>
        ) : filteredBookings.length === 0 ? (
          <div className="profile-empty-container">
            <p className="profile-empty-text">Bạn chưa có lịch đặt</p>
          </div>
        ) : (
          <div className="profile-list-gap">
            {filteredBookings.map((booking) => (
              <BookingCard
                key={booking.id}
                booking={booking}
                onCardClick={handleOpenBookingDetail}
              />
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
