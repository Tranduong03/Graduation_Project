import { useEffect, useMemo, useState } from 'react';
import { useLocation, useNavigate, useParams } from 'react-router-dom';
import {
  Banknote,
  Calendar,
  Check,
  ChevronDown,
  ChevronLeft,
  ChevronUp,
  Coins,
  Copy,
  Download,
  Phone,
  QrCode,
  Trophy,
  Upload,
  Users,
} from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import HoldCountdownBanner from '../../components/booking/HoldCountdownBanner';
import PaymentExpiredView from '../../components/booking/PaymentExpiredView';
import BookingSuccessView from '../../components/booking/BookingSuccessView';
import { useConfirmBookingPayment } from '../../hooks/mutations/useBookingMutations';
import { bookingService } from '../../services/bookingService';
import { mediaService } from '../../services/mediaService';
import { useToast } from '../../context/ToastContext';
import type { BookingDto } from '../../types/booking';
import { getApiErrorMessage } from '../../types';
import styles from './BookingPaymentPage.module.css';

interface PaymentLocationState {
  bookings?: BookingDto[];
  bookerName?: string;
  bookerPhone?: string;
}

const formatDisplayDate = (iso: string) => {
  const d = new Date(iso);
  const dd = String(d.getDate()).padStart(2, '0');
  const mm = String(d.getMonth() + 1).padStart(2, '0');
  const yyyy = d.getFullYear();
  return `${dd}/${mm}/${yyyy}`;
};

const formatHourRange = (startIso: string, endIso: string) => {
  const fmt = (iso: string) => {
    const d = new Date(iso);
    return `${d.getHours()}h${String(d.getMinutes()).padStart(2, '0')}`;
  };
  return `${fmt(startIso)} - ${fmt(endIso)}`;
};

export default function BookingPaymentPage() {
  const { bookingId } = useParams<{ bookingId?: string }>();
  const location = useLocation();
  const navigate = useNavigate();
  const { toast } = useToast();
  const confirmPaymentMutation = useConfirmBookingPayment();

  const navState = (location.state as PaymentLocationState | null) ?? null;

  const [bookings, setBookings] = useState<BookingDto[]>(navState?.bookings ?? []);
  const [loading, setLoading] = useState<boolean>(!navState?.bookings?.length && Boolean(bookingId));
  const [isDetailsExpanded, setIsDetailsExpanded] = useState<boolean>(true);
  const [copiedAccount, setCopiedAccount] = useState<boolean>(false);
  const [receiptUrl, setReceiptUrl] = useState<string>('');
  const [uploadingReceipt, setUploadingReceipt] = useState<boolean>(false);
  const [viewMode, setViewMode] = useState<'paying' | 'expired' | 'success'>('paying');

  useEffect(() => {
    if (navState?.bookings && navState.bookings.length > 0) {
      const first = navState.bookings[0];
      if (first.status === 'CANCELLED') {
        setViewMode('expired');
      } else if (first.status === 'PENDING' || first.status === 'CONFIRMED') {
        setViewMode('success');
      }
      return;
    }

    if (!bookingId) {
      navigate('/reservedBooking', { replace: true });
      return;
    }

    let cancelled = false;
    setLoading(true);
    bookingService
      .getBookingById(bookingId)
      .then((data) => {
        if (cancelled) return;
        setBookings([data]);
        if (data.status === 'CANCELLED') {
          setViewMode('expired');
        } else if (data.status === 'PENDING' || data.status === 'CONFIRMED') {
          setViewMode('success');
        } else if (data.holdExpiresAt && new Date(data.holdExpiresAt).getTime() <= Date.now()) {
          setViewMode('expired');
        }
      })
      .catch((err) => {
        if (!cancelled) {
          toast.error('Không thể tải thông tin đơn đặt sân: ' + getApiErrorMessage(err));
          navigate('/reservedBooking', { replace: true });
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [bookingId, navState, navigate, toast]);

  const primaryBooking = bookings[0];

  const holdExpiresAt = useMemo(() => {
    if (!primaryBooking) return null;
    if (primaryBooking.holdExpiresAt) return primaryBooking.holdExpiresAt;
    // Fallback 180s từ thời điểm tạo đơn
    return new Date(new Date(primaryBooking.createdAt).getTime() + 180 * 1000).toISOString();
  }, [primaryBooking]);

  const totalAmount = useMemo(
    () => bookings.reduce((sum, b) => sum + b.totalPrice, 0),
    [bookings],
  );

  const bookerName = navState?.bookerName || primaryBooking?.bookerName || 'Khách đặt sân';
  const bookerPhone = navState?.bookerPhone || primaryBooking?.bookerPhone || 'Chưa cập nhật';

  const qrImageUrl = useMemo(() => {
    if (!primaryBooking) return null;
    if (primaryBooking.venueBankQrUrl) return primaryBooking.venueBankQrUrl;
    if (primaryBooking.venueBankName && primaryBooking.venueBankAccountNumber) {
      const bank = encodeURIComponent(primaryBooking.venueBankName.trim());
      const acc = encodeURIComponent(primaryBooking.venueBankAccountNumber.trim());
      const addInfo = encodeURIComponent(`DAT SAN ${primaryBooking.orderNumber || ''}`.trim());
      const accName = encodeURIComponent(primaryBooking.venueBankAccountName || primaryBooking.venueName);
      return `https://img.vietqr.io/image/${bank}-${acc}-compact2.png?amount=${Math.round(totalAmount)}&addInfo=${addInfo}&accountName=${accName}`;
    }
    return null;
  }, [primaryBooking, totalAmount]);

  const handleCopyAccount = async () => {
    const account = primaryBooking?.venueBankAccountNumber;
    if (!account) {
      toast.info('Sân chưa cập nhật số tài khoản ngân hàng.');
      return;
    }
    try {
      await navigator.clipboard.writeText(account);
      setCopiedAccount(true);
      toast.success('Đã sao chép số tài khoản!');
      window.setTimeout(() => setCopiedAccount(false), 2000);
    } catch {
      toast.error('Không thể sao chép số tài khoản.');
    }
  };

  const handleDownloadQr = () => {
    if (!qrImageUrl) {
      toast.info('Chưa có ảnh mã QR để tải xuống.');
      return;
    }
    const link = document.createElement('a');
    link.href = qrImageUrl;
    link.download = `QR-Don-${primaryBooking?.orderNumber ?? 'SportConnect'}.png`;
    link.target = '_blank';
    link.rel = 'noopener noreferrer';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  };

  const handleUploadReceipt = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setUploadingReceipt(true);
    try {
      const uploaded = await mediaService.uploadImage(file);
      setReceiptUrl(uploaded.url);
      toast.success('Đã tải ảnh hóa đơn chuyển khoản lên hệ thống!');
    } catch (error: unknown) {
      toast.error('Không thể tải ảnh hóa đơn: ' + getApiErrorMessage(error));
    } finally {
      setUploadingReceipt(false);
    }
  };

  const handleConfirmTransfer = async () => {
    if (bookings.length === 0) return;
    if (!receiptUrl.trim()) {
      toast.warning('Vui lòng tải lên hình ảnh hóa đơn chuyển khoản để khóa sân!');
      return;
    }
    try {
      await Promise.all(
        bookings.map((b) =>
          confirmPaymentMutation.mutateAsync({ bookingId: b.id, receiptUrl: receiptUrl.trim() }),
        ),
      );
      setViewMode('success');
    } catch (error: unknown) {
      const msg = getApiErrorMessage(error);
      if (msg.toLowerCase().includes('quá giờ') || msg.toLowerCase().includes('expired')) {
        setViewMode('expired');
      } else {
        toast.error(msg || 'Không thể xác nhận thanh toán. Vui lòng thử lại.');
      }
    }
  };

  if (loading || !primaryBooking) {
    return (
      <MainLayout noPaddingBottom={true}>
        <div className={styles.loadingState}>Đang tải thông tin thanh toán...</div>
      </MainLayout>
    );
  }

  if (viewMode === 'expired') {
    return (
      <MainLayout noPaddingBottom={true}>
        <PaymentExpiredView
          onViewCancelled={() => navigate('/reservedBooking')}
          onGoBack={() =>
            primaryBooking.venueId
              ? navigate(`/UserBooking?venueId=${primaryBooking.venueId}`)
              : navigate('/')
          }
        />
      </MainLayout>
    );
  }

  if (viewMode === 'success') {
    return (
      <MainLayout noPaddingBottom={true}>
        <BookingSuccessView
          orderNumber={primaryBooking.orderNumber}
          venueName={primaryBooking.venueName}
          totalPrice={totalAmount}
          onGoBookings={() => navigate('/reservedBooking')}
          onGoHome={() => navigate('/')}
        />
      </MainLayout>
    );
  }

  return (
    <MainLayout noPaddingBottom={true}>
      <div className={styles.page}>
        {/* Header */}
        <header className={styles.header}>
          <button
            type="button"
            onClick={() => navigate(-1)}
            className={styles.backBtn}
            aria-label="Quay lại"
          >
            <ChevronLeft size={24} color="#ffffff" />
          </button>
          <h1 className={styles.headerTitle}>Thanh toán</h1>
          <div className={styles.headerSpacer} />
        </header>

        {/* Banner đếm ngược 180s với thanh tiến trình giảm dần & đổi màu */}
        {holdExpiresAt ? (
          <HoldCountdownBanner
            expiresAtIso={holdExpiresAt}
            totalSeconds={180}
            onExpire={() => setViewMode('expired')}
          />
        ) : null}

        <div className={styles.content}>
          {/* Card 1: Thông tin lịch đặt */}
          <section className={styles.card}>
            <button
              type="button"
              className={styles.cardHeaderBtn}
              onClick={() => setIsDetailsExpanded((v) => !v)}
              aria-expanded={isDetailsExpanded}
            >
              <span className={styles.cardTitle}>Thông tin lịch đặt</span>
              {isDetailsExpanded ? (
                <ChevronUp size={20} color="#475569" />
              ) : (
                <ChevronDown size={20} color="#475569" />
              )}
            </button>

            {isDetailsExpanded ? (
              <div className={styles.infoList}>
                <div className={styles.infoRow}>
                  <span className={styles.iconBox}>
                    <Users size={18} />
                  </span>
                  <div className={styles.infoText}>
                    <span className={styles.infoLabel}>Tên</span>
                    <span className={styles.infoValue}>{bookerName}</span>
                  </div>
                </div>

                <div className={styles.infoRow}>
                  <span className={styles.iconBox}>
                    <Phone size={18} />
                  </span>
                  <div className={styles.infoText}>
                    <span className={styles.infoLabel}>SĐT</span>
                    <span className={styles.infoValue}>{bookerPhone}</span>
                  </div>
                </div>

                <div className={styles.infoRow}>
                  <span className={styles.iconBox}>
                    <Trophy size={18} />
                  </span>
                  <div className={styles.infoText}>
                    <span className={styles.infoLabel}>Mã đơn</span>
                    <span className={styles.infoValue}>
                      #{primaryBooking.orderNumber || primaryBooking.id.slice(0, 6).toUpperCase()}
                    </span>
                  </div>
                </div>

                <div className={styles.infoRow}>
                  <span className={styles.iconBox}>
                    <Calendar size={18} />
                  </span>
                  <div className={styles.infoText}>
                    <span className={styles.infoLabel}>Chi tiết đơn</span>
                    <span className={styles.infoValue}>
                      {formatDisplayDate(primaryBooking.startTime)}
                    </span>
                    <div className={styles.slotList}>
                      {bookings.map((b) => (
                        <div key={b.id} className={styles.slotItem}>
                          - {b.courtName}: {formatHourRange(b.startTime, b.endTime)}
                        </div>
                      ))}
                    </div>
                  </div>
                </div>

                <div className={styles.infoRow}>
                  <span className={styles.iconBox}>
                    <Banknote size={18} />
                  </span>
                  <div className={styles.infoText}>
                    <span className={styles.infoLabel}>Tổng đơn</span>
                    <span className={styles.infoValue}>
                      {totalAmount.toLocaleString('vi-VN')} <span className={styles.vnd}>đ</span>
                    </span>
                  </div>
                </div>

                <div className={styles.infoRow}>
                  <span className={styles.iconBox}>
                    <Coins size={18} />
                  </span>
                  <div className={styles.infoText}>
                    <span className={styles.infoLabel}>Cần thanh toán</span>
                    <span className={styles.infoValue}>
                      {totalAmount.toLocaleString('vi-VN')} <span className={styles.vnd}>đ</span>
                    </span>
                  </div>
                </div>
              </div>
            ) : null}
          </section>

          {/* Khu vực Phương thức thanh toán */}
          <h2 className={styles.sectionHeading}>Phương thức thanh toán</h2>

          <section className={styles.paymentCard}>
            <div className={styles.qrMethodRow}>
              <div className={styles.qrPreview}>
                {qrImageUrl ? (
                  <img
                    src={qrImageUrl}
                    alt={`Mã QR thanh toán ${primaryBooking.venueName}`}
                    className={styles.qrImage}
                  />
                ) : (
                  <div className={styles.qrFallback}>
                    <QrCode size={42} color="#166534" />
                    <span>QR sân</span>
                  </div>
                )}
              </div>

              <div className={styles.bankInfo}>
                <div className={styles.accountHolder}>
                  {(primaryBooking.venueBankAccountName || primaryBooking.venueName).toUpperCase()}
                </div>
                <div className={styles.accountNumberRow}>
                  <span className={styles.accountLabel}>Số tài khoản:</span>{' '}
                  <span className={styles.accountNumber}>
                    {primaryBooking.venueBankAccountNumber || 'Liên hệ chủ sân'}
                  </span>
                </div>
                <div className={styles.bankName}>
                  {primaryBooking.venueBankName || 'Chuyển khoản ngân hàng'}
                </div>
              </div>

              <div className={styles.qrActions}>
                <button
                  type="button"
                  onClick={handleCopyAccount}
                  className={styles.iconActionBtn}
                  aria-label="Sao chép số tài khoản"
                  title="Sao chép số tài khoản"
                >
                  {copiedAccount ? <Check size={18} color="#16a34a" /> : <Copy size={18} />}
                </button>
                <button
                  type="button"
                  onClick={handleDownloadQr}
                  className={styles.downloadBtn}
                  aria-label="Tải mã QR"
                  title="Tải mã QR"
                >
                  <Download size={18} />
                </button>
              </div>
            </div>

            <div className={styles.transferNote}>
              Nội dung chuyển khoản:{' '}
              <strong>
                DAT SAN #{primaryBooking.orderNumber || primaryBooking.id.slice(0, 6).toUpperCase()}
              </strong>
            </div>

            <div className={styles.receiptUploadBox}>
              <div className={styles.receiptUploadTitle}>
                Ảnh bill chuyển khoản <span className={styles.requiredMark}>*</span>
              </div>
              <p className={styles.receiptUploadHint}>
                Tải ảnh biên lai chuyển khoản để khóa khung giờ sân và gửi chủ sân kiểm tra duyệt đơn.
              </p>
              <label className={styles.uploadLabel}>
                <Upload size={16} />
                <span>
                  {uploadingReceipt
                    ? 'Đang tải ảnh lên...'
                    : receiptUrl
                      ? 'Đổi ảnh hóa đơn khác'
                      : 'Chọn ảnh biên lai chuyển khoản'}
                </span>
                <input
                  type="file"
                  accept="image/*"
                  onChange={handleUploadReceipt}
                  disabled={uploadingReceipt}
                  className={styles.hiddenFileInput}
                />
              </label>
              {receiptUrl && (
                <div className={styles.receiptPreviewWrap}>
                  <img
                    src={receiptUrl}
                    alt="Ảnh biên lai chuyển khoản"
                    className={styles.receiptPreviewImg}
                  />
                </div>
              )}
            </div>
          </section>
        </div>

        {/* Sticky Footer */}
        <footer className={styles.footer}>
          <div className={styles.footerRow}>
            <span className={styles.footerMuted}>Thanh toán:</span>
            <span className={styles.footerStrong}>Tiền sân</span>
          </div>
          <div className={styles.footerRow}>
            <span className={styles.footerTotalLabel}>Tổng :</span>
            <span className={styles.footerTotalPrice}>
              {totalAmount.toLocaleString('vi-VN')} <span className={styles.vnd}>đ</span>
            </span>
          </div>
          <button
            type="button"
            onClick={handleConfirmTransfer}
            disabled={confirmPaymentMutation.isPending || uploadingReceipt || !receiptUrl}
            className={styles.confirmBtn}
          >
            {confirmPaymentMutation.isPending
              ? 'Đang xác nhận...'
              : receiptUrl
                ? 'Xác nhận đã chuyển khoản & khóa sân'
                : 'Vui lòng tải ảnh bill chuyển khoản'}
          </button>
        </footer>
      </div>
    </MainLayout>
  );
}
