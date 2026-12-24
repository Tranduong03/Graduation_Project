import { CalendarCheck2, CheckCircle2, Home } from 'lucide-react';
import styles from './BookingSuccessView.module.css';

interface BookingSuccessViewProps {
  orderNumber?: number;
  venueName?: string;
  totalPrice: number;
  onGoHome: () => void;
  onGoBookings: () => void;
}

export default function BookingSuccessView({
  orderNumber,
  venueName,
  totalPrice,
  onGoHome,
  onGoBookings,
}: BookingSuccessViewProps) {
  return (
    <div className={styles.container}>
      <main className={styles.body}>
        <div className={styles.iconWrap} aria-hidden="true">
          <CheckCircle2 size={72} strokeWidth={2.2} color="#16a34a" />
        </div>

        <h1 className={styles.title}>Đặt lịch thành công!</h1>
        <p className={styles.subtitle}>
          Cảm ơn bạn đã xác nhận chuyển khoản. Chủ sân sẽ kiểm tra và xác nhận đơn đặt sân của bạn trong giây lát.
        </p>

        <div className={styles.summaryCard}>
          {orderNumber ? (
            <div className={styles.summaryRow}>
              <span className={styles.summaryLabel}>Mã đơn</span>
              <span className={styles.summaryValue}>#{orderNumber}</span>
            </div>
          ) : null}
          {venueName ? (
            <div className={styles.summaryRow}>
              <span className={styles.summaryLabel}>Cơ sở sân</span>
              <span className={styles.summaryValue}>{venueName}</span>
            </div>
          ) : null}
          <div className={styles.summaryRow}>
            <span className={styles.summaryLabel}>Tổng thanh toán</span>
            <span className={styles.summaryPrice}>{totalPrice.toLocaleString('vi-VN')} đ</span>
          </div>
        </div>
      </main>

      <footer className={styles.footer}>
        <button type="button" onClick={onGoBookings} className={styles.primaryBtn}>
          <CalendarCheck2 size={18} />
          <span>XEM DANH SÁCH ĐẶT LỊCH</span>
        </button>
        <button type="button" onClick={onGoHome} className={styles.secondaryBtn}>
          <Home size={18} />
          <span>QUAY VỀ TRANG CHỦ</span>
        </button>
      </footer>
    </div>
  );
}
