import { useState } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import { ChevronLeft, MapPin, Clock, Star, Flag } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import { usePublicVenueDetail } from '../../hooks/queries/usePublicQueries';
import { useVenueAvailability } from '../../hooks/queries/useBookingQueries';
import { useCreateBooking } from '../../hooks/mutations/useBookingMutations';
import { useVenueReviews } from '../../hooks/queries/useReviewQueries';
import { formatOperatingHour } from '../../utils/time';
import { useToast } from '../../context/ToastContext';
import { getAccessToken } from '../../utils/authSession';
import { getApiErrorMessage, type CourtAvailabilityDto, type ReviewDto, type TimeSlotDto } from '../../types';
import styles from './VenueDetailPage.module.css';

interface SelectedSlotRange {
  courtId: string;
  startTime: string;
  endTime: string;
  price: number;
}

export default function VenueDetailPage() {
  const { id: venueId } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { toast } = useToast();

  const [selectedDate, setSelectedDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [selectedSlots, setSelectedSlots] = useState<SelectedSlotRange[]>([]);

  const { data: venue, isLoading: loadingVenue } = usePublicVenueDetail(venueId ?? '');
  const { data: courtsAvailability = [], isLoading: loadingAvailability } = useVenueAvailability(
    venueId ?? '',
    selectedDate,
  );
  const { data: reviews = [] } = useVenueReviews(venueId ?? '');

  const createBookingMutation = useCreateBooking();

  const handleSlotClick = (courtId: string, slot: TimeSlotDto) => {
    if (!slot.isAvailable) return;

    const existingIndex = selectedSlots.findIndex((s) => s.courtId === courtId);

    if (existingIndex === -1) {
      setSelectedSlots([
        ...selectedSlots,
        { courtId, startTime: slot.startTime, endTime: slot.endTime, price: slot.price },
      ]);
    } else {
      const current = selectedSlots[existingIndex];
      const clickStart = new Date(slot.startTime).getTime();
      const clickEnd = new Date(slot.endTime).getTime();
      const currentStart = new Date(current.startTime).getTime();
      const currentEnd = new Date(current.endTime).getTime();

      if (clickStart === currentEnd) {
        const newSlots = [...selectedSlots];
        newSlots[existingIndex] = { ...current, endTime: slot.endTime, price: current.price + slot.price };
        setSelectedSlots(newSlots);
      } else if (clickEnd === currentStart) {
        const newSlots = [...selectedSlots];
        newSlots[existingIndex] = { ...current, startTime: slot.startTime, price: current.price + slot.price };
        setSelectedSlots(newSlots);
      } else if (clickStart >= currentStart && clickEnd <= currentEnd) {
        setSelectedSlots(selectedSlots.filter((s) => s.courtId !== courtId));
      } else {
        const newSlots = [...selectedSlots];
        newSlots[existingIndex] = { courtId, startTime: slot.startTime, endTime: slot.endTime, price: slot.price };
        setSelectedSlots(newSlots);
      }
    }
  };

  const handleBook = async () => {
    if (selectedSlots.length === 0) return;

    const token = getAccessToken();
    if (!token) {
      toast.warning('Vui lòng đăng nhập để đặt sân!');
      navigate('/login');
      return;
    }

    try {
      const bookings = await Promise.all(
        selectedSlots.map((selection) =>
          createBookingMutation.mutateAsync({
            courtId: selection.courtId,
            startTime: selection.startTime,
            endTime: selection.endTime,
          }),
        ),
      );

      setSelectedSlots([]);

      if (bookings.length > 0) {
        navigate('/booking-payment', { state: { bookings } });
      } else {
        toast.success('Đặt lịch thành công!');
        navigate('/reservedBooking');
      }
    } catch (error: unknown) {
      toast.error('Lỗi đặt lịch: ' + getApiErrorMessage(error));
    }
  };

  if (loadingVenue) {
    return (
      <MainLayout>
        <div className={styles.stateMessage}>Đang tải...</div>
      </MainLayout>
    );
  }
  if (!venue) {
    return (
      <MainLayout>
        <div className={styles.stateMessage}>Không tìm thấy sân</div>
      </MainLayout>
    );
  }

  return (
    <MainLayout>
      <div className={`venue-detail-page ${styles.page}`}>
        <button type="button" className={`icon-btn ${styles.backBtn}`} onClick={() => navigate(-1)}>
          <ChevronLeft /> Quay lại
        </button>

        {/* Venue Info */}
        <div className={styles.infoGrid}>
          {venue.avatarUrl ? (
            <img src={venue.avatarUrl} alt={venue.name} className={styles.avatarImg} />
          ) : (
            <div className={styles.avatarFallback}>{venue.name?.substring(0, 2).toUpperCase() || 'SC'}</div>
          )}
          <div className={styles.infoBody}>
            <h1 className={styles.venueName}>{venue.name}</h1>
            <div className={styles.metaRow}>
              <span className={styles.metaItem}>
                <MapPin size={16} /> {venue.address}
              </span>
              <span className={styles.metaItem}>
                <Clock size={16} /> {formatOperatingHour(venue.operatingStartHour)} -{' '}
                {formatOperatingHour(venue.operatingEndHour)}
              </span>
              <span className={styles.metaRating}>
                <Star size={16} fill="#F5A623" /> {venue.rating} ({venue.reviewCount} đánh giá)
              </span>
            </div>

            {venue.sportTypes && venue.sportTypes.length > 0 && (
              <div className={styles.sportTags}>
                {venue.sportTypes.map((sport: string) => (
                  <span key={sport} className={styles.sportBadge}>
                    {sport}
                  </span>
                ))}
              </div>
            )}

            <p className={styles.description}>{venue.description || 'Chưa có mô tả chi tiết cho sân này.'}</p>

            <div className={styles.reportActionRow}>
              <Link
                to={`/feedback?venueId=${venue.id}`}
                className={styles.reportVenueLink}
              >
                <Flag size={14} /> Báo cáo sân vi phạm / lừa đảo
              </Link>
            </div>
          </div>
        </div>

        {/* Venue Gallery */}
        {venue.galleryImages && venue.galleryImages.length > 0 && (
          <div className={styles.section}>
            <h3 className={styles.galleryHeading}>Hình ảnh cơ sở</h3>
            <div className={styles.galleryStrip}>
              {venue.galleryImages.map((img: string, idx: number) => (
                <img key={img} src={img} alt={`Gallery ${idx}`} loading="lazy" className={styles.galleryImg} />
              ))}
            </div>
          </div>
        )}

        {/* Reviews Section */}
        <div className={styles.section}>
          <h3 className={styles.sectionHeading}>Đánh giá từ người chơi</h3>
          {reviews.length === 0 ? (
            <p className={styles.emptyReviews}>Chưa có đánh giá nào cho sân này.</p>
          ) : (
            <div className={styles.reviewList}>
              {reviews.map((review: ReviewDto) => (
                <div key={review.id} className={styles.reviewCard}>
                  <div className={styles.reviewHeader}>
                    <div className={styles.reviewerInfo}>
                      {review.userAvatar ? (
                        <img
                          src={review.userAvatar}
                          alt={review.userName}
                          loading="lazy"
                          className={styles.reviewerAvatar}
                        />
                      ) : (
                        <div className={styles.reviewerAvatarFallback}>
                          {review.userName.charAt(0).toUpperCase()}
                        </div>
                      )}
                      <div>
                        <div className={styles.reviewerName}>{review.userName}</div>
                        <div className={styles.reviewDate}>
                          {new Date(review.createdAt).toLocaleDateString('vi-VN')}
                        </div>
                      </div>
                    </div>
                    <div className={styles.ratingBadge}>
                      <Star size={14} fill="#d97706" color="#d97706" />
                      <span className={styles.ratingValue}>{review.rating}</span>
                    </div>
                  </div>
                  {review.comment && <p className={styles.reviewComment}>{review.comment}</p>}
                </div>
              ))}
            </div>
          )}
        </div>

        {/* Booking Section */}
        <h2 className={styles.sectionHeading}>Đặt lịch sân</h2>

        <div className={styles.datePickerRow}>
          <input
            type="date"
            aria-label="Chọn ngày đặt sân"
            value={selectedDate}
            onChange={(e) => setSelectedDate(e.target.value)}
            className={styles.dateInput}
          />
        </div>

        {loadingAvailability ? (
          <p>Đang tải lịch trống...</p>
        ) : courtsAvailability.length === 0 ? (
          <p>Sân này chưa có sân con nào hoạt động.</p>
        ) : (
          <div className={`booking-grid-container ${styles.gridContainer}`}>
            <table className={styles.gridTable}>
              <thead>
                <tr>
                  <th className={styles.stickyHeaderCell}>Tên Sân</th>
                  {courtsAvailability[0]?.timeSlots.map((slot: TimeSlotDto) => {
                    const timeStr = new Date(slot.startTime).toLocaleTimeString('vi-VN', {
                      hour: '2-digit',
                      minute: '2-digit',
                    });
                    return (
                      <th key={slot.startTime} className={styles.timeHeaderCell}>
                        {timeStr}
                      </th>
                    );
                  })}
                </tr>
              </thead>
              <tbody>
                {courtsAvailability.map((court: CourtAvailabilityDto) => (
                  <tr key={court.courtId}>
                    <td className={styles.stickyCourtCell}>{court.courtName}</td>
                    {court.timeSlots.map((slot: TimeSlotDto) => {
                      const courtSelection = selectedSlots.find((s) => s.courtId === court.courtId);
                      const isSelected =
                        courtSelection &&
                        new Date(slot.startTime) >= new Date(courtSelection.startTime) &&
                        new Date(slot.endTime) <= new Date(courtSelection.endTime);

                      const slotStateClass = isSelected
                        ? styles.slotSelected
                        : slot.isAvailable
                          ? styles.slotAvailable
                          : styles.slotUnavailable;

                      return (
                        <td key={slot.startTime} className={styles.slotTd}>
                          <button
                            type="button"
                            disabled={!slot.isAvailable}
                            onClick={() => handleSlotClick(court.courtId, slot)}
                            className={`${styles.slotBtn} ${slotStateClass}`}
                            title={
                              slot.isAvailable ? `Giá: ${slot.price.toLocaleString('vi-VN')}đ` : 'Đã có người đặt'
                            }
                          >
                            {isSelected ? 'Đang chọn' : slot.isAvailable ? `${slot.price / 1000}k` : 'Hết'}
                          </button>
                        </td>
                      );
                    })}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {/* Checkout Bar */}
        {selectedSlots.length > 0 && (
          <div className={styles.checkoutBar}>
            <div>
              <h3 className={styles.checkoutTitle}>Thông tin đặt sân ({selectedSlots.length} sân)</h3>
              {selectedSlots.map((s) => {
                const courtName = courtsAvailability.find((c) => c.courtId === s.courtId)?.courtName;
                return (
                  <p key={s.courtId} className={styles.checkoutSlotLine}>
                    <strong>{courtName}:</strong>{' '}
                    {new Date(s.startTime).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })} -{' '}
                    {new Date(s.endTime).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}
                  </p>
                );
              })}
            </div>
            <div className={styles.checkoutRight}>
              <div className={styles.totalWrap}>
                <div className={styles.totalLabel}>Tổng tiền tạm tính</div>
                <div className={styles.totalAmount}>
                  {selectedSlots.reduce((sum, s) => sum + s.price, 0).toLocaleString('vi-VN')} đ
                </div>
              </div>
              <button
                type="button"
                onClick={handleBook}
                disabled={createBookingMutation.isPending}
                className={styles.bookSubmitBtn}
              >
                {createBookingMutation.isPending ? 'Đang xử lý...' : 'XÁC NHẬN ĐẶT SÂN'}
              </button>
            </div>
          </div>
        )}
      </div>
    </MainLayout>
  );
}
