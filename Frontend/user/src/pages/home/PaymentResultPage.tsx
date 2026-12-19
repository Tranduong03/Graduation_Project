import { useSearchParams, useNavigate } from 'react-router-dom';
import { CheckCircle2, XCircle, Clock, Calendar, ArrowRight, Home } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import styles from './PaymentResultPage.module.css';

export default function PaymentResultPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();

  const status = searchParams.get('status');
  const bookingId = searchParams.get('bookingId');
  const isSuccess = status === 'success';
  const isPending = status === 'pending';

  return (
    <MainLayout>
      <div className={styles.wrapper}>
        <div className={styles.card}>
          {isSuccess ? (
            <div className={styles.statusSection}>
              <div className={`${styles.iconCircle} ${styles.iconSuccess}`}>
                <CheckCircle2 size={48} />
              </div>
              <h2 className={styles.title}>Thanh toán thành công!</h2>
              <p className={styles.subtitle}>
                Đơn đặt sân của bạn đã được xác nhận. Chúc bạn có những giây phút thể thao vui vẻ!
              </p>
            </div>
          ) : isPending ? (
            <div className={styles.statusSection}>
              <div className={`${styles.iconCircle} ${styles.iconPending}`}>
                <Clock size={48} />
              </div>
              <h2 className={styles.title}>Đang chờ xác nhận thanh toán</h2>
              <p className={styles.subtitle}>
                Giao dịch của bạn đang được hệ thống đối soát với VNPay. Vui lòng kiểm tra lại trong Lịch sử đặt sân sau vài phút.
              </p>
            </div>
          ) : (
            <div className={styles.statusSection}>
              <div className={`${styles.iconCircle} ${styles.iconFailed}`}>
                <XCircle size={48} />
              </div>
              <h2 className={styles.title}>Thanh toán thất bại</h2>
              <p className={styles.subtitle}>
                Giao dịch của bạn đã bị hủy hoặc gặp lỗi trong quá trình xử lý thanh toán.
              </p>
            </div>
          )}

          {bookingId && (
            <div className={styles.bookingInfoBox}>
              <div className={styles.bookingLabel}>Mã đơn đặt sân:</div>
              <div className={styles.bookingId}>{bookingId}</div>
            </div>
          )}

          <div className={styles.actions}>
            <button type="button" onClick={() => navigate('/reservedBooking')} className={styles.primaryBtn}>
              <Calendar size={18} />
              Xem lịch sử đặt sân
              <ArrowRight size={16} />
            </button>

            <button type="button" onClick={() => navigate('/')} className={styles.secondaryBtn}>
              <Home size={18} />
              Quay lại trang chủ
            </button>
          </div>
        </div>
      </div>
    </MainLayout>
  );
}
