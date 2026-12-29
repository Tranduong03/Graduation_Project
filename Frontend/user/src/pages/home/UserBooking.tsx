import { useState } from 'react';
import { useSearchParams, useNavigate } from 'react-router-dom';
import { ChevronLeft, ChevronDown, ChevronUp } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import { usePublicVenueDetail, useSportCategories } from '../../hooks/queries/usePublicQueries';
import { useVenueAvailability } from '../../hooks/queries/useBookingQueries';
import { useHoldSlots } from '../../hooks/mutations/useBookingMutations';
import { useBookingRealtime } from '../../hooks/useBookingRealtime';
import BookingGrid from '../../components/booking/BookingGrid';
import VenuePricingOverlay from '../../components/booking/VenuePricingOverlay';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage } from '../../types';
import type { SlotAvailabilityEventDto, TimeSlotDto } from '../../types/booking';
import { compareCourtNames, groupAndSortCourts } from '../../utils/courtGrouping';

export default function UserBooking() {
  const [searchParams] = useSearchParams();
  const venueId = searchParams.get('venueId');
  const navigate = useNavigate();
  const { toast } = useToast();

  // Selected date (default: today)
  const getLocalDateString = (d: Date) => {
    const year = d.getFullYear();
    const month = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  };

  const [selectedDate, setSelectedDate] = useState<string>(
    getLocalDateString(new Date())
  );

  // Selected slots: [{ courtId, courtName, startTime, endTime, price }]
  const [selectedSlots, setSelectedSlots] = useState<{
    courtId: string;
    courtName: string;
    startTime: string;
    endTime: string;
    price: number;
  }[]>([]);

  const [isSummaryExpanded, setIsSummaryExpanded] = useState(true);
  const [showPricingView, setShowPricingView] = useState(false);

  // API Queries & Mutations
  const { data: venue, isLoading: loadingVenue } = usePublicVenueDetail(venueId || '');
  const { data: courtsAvailability = [], isLoading: loadingAvailability } = useVenueAvailability(venueId || '', selectedDate);
  const { data: sportsCategories = [] } = useSportCategories();
  const holdSlotsMutation = useHoldSlots();

  useBookingRealtime({
    venueId,
    date: selectedDate,
    onRemoteEvents: (events: SlotAvailabilityEventDto[]) => {
      const blockingEvents = events.filter(
        (e) => e.eventType === 'HELD' || e.eventType === 'BOOKED' || e.eventType === 'BLOCKED',
      );
      if (blockingEvents.length === 0) return;

      setSelectedSlots((prev) =>
        prev.filter((sel) => {
          const selStart = new Date(sel.startTime).getTime();
          const selEnd = new Date(sel.endTime).getTime();
          const conflicted = blockingEvents.some((ev) => {
            if (ev.courtId.toLowerCase() !== sel.courtId.toLowerCase()) return false;
            const evStart = new Date(ev.startTime).getTime();
            const evEnd = new Date(ev.endTime).getTime();
            return evStart < selEnd && evEnd > selStart;
          });
          return !conflicted;
        })
      );
    },
  });

  const slotScopeKey = `${venueId ?? ''}_${selectedDate}`;
  const [prevSlotScopeKey, setPrevSlotScopeKey] = useState(slotScopeKey);
  if (prevSlotScopeKey !== slotScopeKey) {
    setPrevSlotScopeKey(slotScopeKey);
    setSelectedSlots([]);
  }

  const isOnlineBookingEnabled = venue?.allowOnlineBooking !== false;
  const contactZaloOrPhone = venue?.zaloContact || venue?.contactPhone || '';

  const handleSlotClick = (courtId: string, courtName: string, slot: TimeSlotDto) => {
    if (!isOnlineBookingEnabled) {
      toast.info('Sân hiện tắt đặt lịch trực tuyến. Vui lòng liên hệ Zalo / SĐT để đặt sân.');
      return;
    }
    setSelectedSlots((prev) => {
      const isAlreadySelected = prev.some(
        (s) => s.courtId === courtId && s.startTime === slot.startTime
      );

      if (isAlreadySelected) {
        return prev.filter(
          (s) => !(s.courtId === courtId && s.startTime === slot.startTime)
        );
      }

      return [
        ...prev,
        { courtId, courtName, startTime: slot.startTime, endTime: slot.endTime, price: slot.price },
      ];
    });
  };

  const courtOrderMap = new Map<string, number>();
  let courtOrderIndex = 0;
  groupAndSortCourts(courtsAvailability, sportsCategories).forEach(({ courts }) => {
    courts.forEach((court) => {
      courtOrderMap.set(court.courtId, courtOrderIndex++);
    });
  });

  // Grouping contiguous slots of the same court, ordered to match BookingGrid top-to-bottom
  const getGroupedBookings = () => {
    const byCourt: { [courtId: string]: typeof selectedSlots } = {};
    selectedSlots.forEach(s => {
      if (!byCourt[s.courtId]) byCourt[s.courtId] = [];
      byCourt[s.courtId].push(s);
    });

    const grouped: { courtId: string; courtName: string; startTime: string; endTime: string; price: number }[] = [];

    Object.keys(byCourt).forEach(courtId => {
      const courtSlots = byCourt[courtId];
      // Sort chronologically
      courtSlots.sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());

      if (courtSlots.length === 0) return;

      let currentBlock = { ...courtSlots[0] };

      for (let i = 1; i < courtSlots.length; i++) {
        const nextSlot = courtSlots[i];
        const currentEnd = new Date(currentBlock.endTime).getTime();
        const nextStart = new Date(nextSlot.startTime).getTime();

        if (currentEnd === nextStart) {
          // Contiguous, merge
          currentBlock.endTime = nextSlot.endTime;
          currentBlock.price += nextSlot.price;
        } else {
          // Push current, start new block
          grouped.push(currentBlock);
          currentBlock = { ...nextSlot };
        }
      }
      grouped.push(currentBlock);
    });

    grouped.sort((a, b) => {
      const orderA = courtOrderMap.get(a.courtId) ?? Number.MAX_SAFE_INTEGER;
      const orderB = courtOrderMap.get(b.courtId) ?? Number.MAX_SAFE_INTEGER;
      if (orderA !== orderB) return orderA - orderB;

      const nameDiff = compareCourtNames(a.courtName, b.courtName);
      if (nameDiff !== 0) return nameDiff;

      return new Date(a.startTime).getTime() - new Date(b.startTime).getTime();
    });

    return grouped;
  };

  const groupedBookings = getGroupedBookings();
  const totalPriceSum = selectedSlots.reduce((sum, s) => sum + s.price, 0);

  const totalHoursStr = (() => {
    const totalMinutes = selectedSlots.reduce((sum, slot) => {
      const diff = new Date(slot.endTime).getTime() - new Date(slot.startTime).getTime();
      return sum + (diff / 60000);
    }, 0);
    const hours = Math.floor(totalMinutes / 60);
    const minutes = totalMinutes % 60;
    return `${hours}h${minutes.toString().padStart(2, '0')}`;
  })();

  const handleBookNext = async () => {
    if (groupedBookings.length === 0 || !venueId) return;

    const token = localStorage.getItem('token');
    if (!token) {
      toast.warning('Vui lòng đăng nhập để tiến hành đặt lịch!');
      navigate('/login');
      return;
    }

    try {
      const holdResult = await holdSlotsMutation.mutateAsync({
        venueId,
        slots: groupedBookings.map((b) => ({
          courtId: b.courtId,
          startTime: b.startTime,
          endTime: b.endTime,
        })),
      });

      navigate('/UserBooking/confirm', {
        state: {
          venueId,
          selectedDate,
          groupedBookings,
          totalPriceSum,
          totalHoursStr,
          holdExpiresAt: holdResult.holdExpiresAt,
          holdDurationSeconds: holdResult.holdDurationSeconds,
        },
      });
    } catch (error: unknown) {
      toast.error(getApiErrorMessage(error) || 'Khung giờ bạn chọn không còn trống.');
    }
  };

  const formatTimeHeader = (timeStr: string) => {
    const dateObj = new Date(timeStr);
    const hours = dateObj.getHours().toString().padStart(2, '0');
    const minutes = dateObj.getMinutes().toString().padStart(2, '0');
    return `${hours}h${minutes}`;
  };

  // Generate next 14 days for date carousel
  const dateList = Array.from({ length: 14 }).map((_, index) => {
    const d = new Date();
    d.setDate(d.getDate() + index);
    return d;
  });

  const getDayOfWeekName = (dateObj: Date) => {
    const days = ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'];
    const todayStr = getLocalDateString(new Date());
    const targetStr = getLocalDateString(dateObj);
    if (todayStr === targetStr) {
      return 'Hôm nay';
    }
    return days[dateObj.getDay()];
  };

  if (!venueId) {
    return (
      <MainLayout noPaddingBottom={true}>
        <div style={{ padding: 40, textAlign: 'center', color: '#64748b' }}>
          Yêu cầu mã sân (venueId) hợp lệ để thực hiện đặt lịch.
        </div>
      </MainLayout>
    );
  }

  const activeIndex = (() => {
    const idx = dateList.findIndex(d => getLocalDateString(d) === selectedDate);
    if (idx !== -1) return idx;
    return 14;
  })();

  return (
    <MainLayout noPaddingBottom={true}>
      <div className="user-booking-container">
        {/* Dark Green Header Box */}
        <div className="booking-header-box">
          {/* Top Row: Back arrow, Title */}
          <div className="booking-header-top-row">
            <button
              onClick={() => navigate(-1)}
              className="booking-back-btn"
            >
              <ChevronLeft size={24} color="#ffffff" />
            </button>
            
            <div style={{ flex: 1, textAlign: 'center' }}>
              <h1 className="booking-header-title">
                Đặt lịch ngày trực quan
              </h1>
            </div>

            <div style={{ width: 24 }} /> {/* Spacer to balance back arrow */}
          </div>

          {/* Middle Row: Legend indicators */}
          <div className="booking-legend-container">
            <div className="booking-legend-item">
              <div className="booking-legend-color available" />
              <span className="booking-legend-text">Trống</span>
            </div>

            <div className="booking-legend-item">
              <div className="booking-legend-color selected" />
              <span className="booking-legend-text">Đang chọn</span>
            </div>

            <div className="booking-legend-item">
              <div className="booking-legend-color booked" />
              <span className="booking-legend-text">Đã đặt</span>
            </div>

            <div className="booking-legend-item">
              <div className="booking-legend-color locked" />
              <span className="booking-legend-text">Khóa</span>
            </div>
          </div>

          {/* Bottom Row: Link */}
          <div className="booking-header-link-row">
            <button
              type="button"
              onClick={() => setShowPricingView(true)}
              className="booking-header-link"
            >
              Xem sân &amp; bảng giá
            </button>
          </div>
        </div>

        {/* Warning Banner block */}
        <div className="booking-warning-banner">
          {isOnlineBookingEnabled ? (
            <>
              <span className="warning-label">Lưu ý: </span>
              <span className="warning-text">
                Nếu bạn cần đặt lịch cố định vui lòng liên hệ: {venue?.contactPhone || 'SĐT liên hệ'} để được hỗ trợ
              </span>
            </>
          ) : (
            <>
              <span className="warning-label">Tắt đặt lịch online: </span>
              <span className="warning-text">
                Bạn chỉ có thể xem khung giờ trống trên lưới. Vui lòng liên hệ trực tiếp qua Zalo / SĐT:{' '}
                <strong>{contactZaloOrPhone || 'Chưa cập nhật'}</strong> để đặt sân.
              </span>
            </>
          )}
        </div>

        {/* Horizontal Date Picker Carousel */}
        <div className="booking-date-carousel">
          <div 
            className="booking-date-active-indicator"
            style={{ transform: `translateX(${activeIndex * 66}px)` }}
          />
          {dateList.map((dateObj) => {
            const dateStr = getLocalDateString(dateObj);
            const isSelected = dateStr === selectedDate;
            const dayName = getDayOfWeekName(dateObj);
            const dayNum = dateObj.getDate();

            return (
              <button
                key={dateStr}
                onClick={() => setSelectedDate(dateStr)}
                className={`booking-date-btn ${isSelected ? 'active' : ''}`}
              >
                <span className="booking-date-btn-day">
                  {dayName}
                </span>
                <span className="booking-date-btn-num">
                  {dayNum}
                </span>
              </button>
            );
          })}
          
          {/* Custom Date Input wrapper button */}
          <div className={`booking-date-custom-wrapper ${activeIndex === 14 ? 'active' : ''}`}>
            <input
              type="date"
              value={selectedDate}
              onChange={(e) => setSelectedDate(e.target.value)}
              className="booking-date-custom-input"
            />
            <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect>
              <line x1="16" y1="2" x2="16" y2="6"></line>
              <line x1="8" y1="2" x2="8" y2="6"></line>
              <line x1="3" y1="10" x2="21" y2="10"></line>
            </svg>
          </div>
        </div>

        {/* Table Scheduler Grid */}
        <div style={{ width: '100%', overflow: 'hidden', boxSizing: 'border-box' }}>
          <BookingGrid
            courtsAvailability={courtsAvailability}
            selectedSlots={selectedSlots}
            onSlotClick={handleSlotClick}
            loadingAvailability={loadingAvailability}
            sportsCategories={sportsCategories}
          />
        </div>

        {/* Floating/Fixed bottom area containing Summary + Confirm Button */}
        <div className={`booking-bottom-action-bar ${selectedSlots.length > 0 ? 'has-slots' : ''}`}>
          {selectedSlots.length > 0 && (
            <>
              {/* Expand/Collapse Toggle */}
              <div 
                className="booking-summary-toggle"
                onClick={() => setIsSummaryExpanded(!isSummaryExpanded)}
              >
                {isSummaryExpanded ? (
                  <ChevronDown size={20} color="#ffffff" />
                ) : (
                  <ChevronUp size={20} color="#ffffff" />
                )}
              </div>

              {/* Summary Panel inside the sticky bar */}
              {isSummaryExpanded && (
                <div className="booking-summary-panel">
                  <div className="booking-summary-list">
                    {groupedBookings.map((booking, idx) => {
                      const startHourStr = formatTimeHeader(booking.startTime);
                      const endHourStr = formatTimeHeader(booking.endTime);
                      return (
                        <div key={idx} className="booking-summary-row">
                          <span className="booking-summary-court">{booking.courtName}:</span>
                          <span className="booking-summary-time">
                            {startHourStr} - {endHourStr}
                          </span>
                        </div>
                      );
                    })}
                  </div>
                </div>
              )}

              {/* Thin white divider line */}
              {isSummaryExpanded && <div className="booking-summary-divider" />}

              {/* Total hours and total price */}
              <div className="booking-summary-total-row">
                <span>Tổng giờ: {totalHoursStr}</span>
                <span>
                  Tổng tiền: {totalPriceSum.toLocaleString('vi-VN')}{' '}
                  <span style={{ textDecoration: 'underline' }}>đ</span>
                </span>
              </div>
            </>
          )}

          {/* Action Button */}
          <div className="booking-confirm-btn-wrapper">
            {isOnlineBookingEnabled ? (
              <button
                onClick={handleBookNext}
                disabled={selectedSlots.length === 0 || holdSlotsMutation.isPending}
                className="booking-confirm-btn"
              >
                {holdSlotsMutation.isPending ? 'ĐANG GIỮ CHỖ...' : 'TIẾP THEO'}
              </button>
            ) : (
              <a
                href={contactZaloOrPhone ? `https://zalo.me/${contactZaloOrPhone.replace(/\D/g, '')}` : '#'}
                target="_blank"
                rel="noopener noreferrer"
                className="booking-confirm-btn"
              >
                LIÊN HỆ ZALO / SĐT ({contactZaloOrPhone || 'CHỦ SÂN'})
              </a>
            )}
          </div>
        </div>
      </div>

      {showPricingView && (
        <VenuePricingOverlay
          venue={venue}
          isLoading={loadingVenue}
          onClose={() => setShowPricingView(false)}
        />
      )}
    </MainLayout>
  );
}
