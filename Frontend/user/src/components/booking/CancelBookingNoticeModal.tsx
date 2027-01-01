import { X } from 'lucide-react';
import styles from './CancelBookingNoticeModal.module.css';

interface CancelBookingNoticeModalProps {
  open: boolean;
  onClose: () => void;
}

export default function CancelBookingNoticeModal({ open, onClose }: CancelBookingNoticeModalProps) {
  if (!open) return null;

  return (
    <div className={styles.overlay} role="dialog" aria-modal="true" aria-labelledby="cancel-booking-notice-title">
      <div className={styles.dialog}>
        <div className={styles.header}>
          <h3 id="cancel-booking-notice-title" className={styles.title}>
            Hủy đặt lịch
          </h3>
          <button
            type="button"
            className={styles.closeBtn}
            onClick={onClose}
            aria-label="Đóng thông báo"
          >
            <X size={20} />
          </button>
        </div>
        <p className={styles.body}>
          Bạn vui lòng liên hệ chủ sân để hủy lịch đặt nhé
        </p>
        <div className={styles.actions}>
          <button type="button" className={styles.confirmBtn} onClick={onClose}>
            Đồng ý
          </button>
        </div>
      </div>
    </div>
  );
}
