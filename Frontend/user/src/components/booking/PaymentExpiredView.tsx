import { ChevronLeft, Clock, X } from 'lucide-react';
import styles from './PaymentExpiredView.module.css';

interface PaymentExpiredViewProps {
  onViewCancelled: () => void;
  onGoBack: () => void;
}

export default function PaymentExpiredView({
  onViewCancelled,
  onGoBack,
}: PaymentExpiredViewProps) {
  return (
    <div className={styles.container}>
      <header className={styles.header}>
        <button
          type="button"
          onClick={onGoBack}
          className={styles.backBtn}
          aria-label="Quay lại"
        >
          <ChevronLeft size={24} color="#ffffff" />
        </button>
        <h1 className={styles.headerTitle}>Thanh toán</h1>
        <div className={styles.headerSpacer} />
      </header>

      <main className={styles.body}>
        <div className={styles.illustration} aria-hidden="true">
          <div className={styles.clockCircle}>
            <Clock size={86} strokeWidth={2.2} className={styles.clockIcon} />
          </div>
          <div className={styles.badgeCross}>
            <X size={34} strokeWidth={3.2} color="#ffffff" />
          </div>
        </div>

        <p className={styles.message}>
          Đơn đã quá giờ thanh toán. Vui lòng tạo đơn mới
        </p>
      </main>

      <footer className={styles.footer}>
        <button
          type="button"
          onClick={onViewCancelled}
          className={styles.primaryBtn}
        >
          XEM LỊCH ĐÃ HỦY
        </button>
        <button
          type="button"
          onClick={onGoBack}
          className={styles.secondaryBtn}
        >
          QUAY VỀ
        </button>
      </footer>
    </div>
  );
}
