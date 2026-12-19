import { Clock, XCircle } from 'lucide-react';
import styles from './OwnerOnboarding.module.css';

export function StepPending({ onBack }: { onBack: () => void }) {
  return (
    <div className={styles.statusCenter}>
      <div className={styles.statusCirclePending}>
        <Clock size={44} color="#facc15" />
      </div>
      <h2 className={styles.statusTitle}>Yêu cầu đang xử lý</h2>
      <p className={styles.statusDesc}>
        Hồ sơ Chủ sân của bạn đã được tiếp nhận.
        <br />
        Admin sẽ liên hệ xác minh trong thời gian sớm nhất.
      </p>
      <div className={`${styles.card} ${styles.supportCard}`}>
        <p className={styles.supportText}>
          📞 Hotline: <strong className={styles.whiteStrong}>0901 234 567</strong>
          <br />
          💬 Zalo / Facebook: <strong className={styles.whiteStrong}>SportConnect Vietnam</strong>
        </p>
      </div>
      <button
        type="button"
        className={`${styles.btnPrimary} ${styles.btnNeutral}`}
        onClick={onBack}
      >
        Quay về trang cá nhân
      </button>
    </div>
  );
}

export function StepRejected({
  reason,
  onBack,
}: {
  reason: string;
  onBack: () => void;
}) {
  return (
    <div className={styles.statusCenter}>
      <div className={styles.statusCircleRejected}>
        <XCircle size={44} color="#f87171" />
      </div>
      <h2 className={`${styles.statusTitle} ${styles.statusTitleRejected}`}>Yêu cầu bị từ chối</h2>
      <p className={styles.statusDesc}>Rất tiếc, hồ sơ của bạn không được duyệt lần này.</p>
      {reason && (
        <div className={`${styles.card} ${styles.rejectReasonCard}`}>
          <p className={styles.rejectReasonText}>
            <strong>Lý do:</strong> {reason}
          </p>
        </div>
      )}
      <button
        type="button"
        className={`${styles.btnPrimary} ${styles.btnNeutral}`}
        onClick={onBack}
      >
        Quay về trang cá nhân
      </button>
    </div>
  );
}
