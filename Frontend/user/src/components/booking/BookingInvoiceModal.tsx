import { useQuery } from '@tanstack/react-query';
import { Printer, ReceiptText, X } from 'lucide-react';
import { bookingService } from '../../services/bookingService';
import { formatDateShort, formatTimeShort } from '../../utils/time';
import styles from './BookingInvoiceModal.module.css';

interface BookingInvoiceModalProps {
  bookingId: string | null;
  onClose: () => void;
}

const formatVnd = (n: number) => `${new Intl.NumberFormat('vi-VN').format(Math.round(n || 0))} đ`;

export default function BookingInvoiceModal({ bookingId, onClose }: BookingInvoiceModalProps) {
  const { data: invoice, isLoading, isError } = useQuery({
    queryKey: ['booking-invoice', bookingId],
    queryFn: () => bookingService.getBookingInvoice(bookingId!),
    enabled: Boolean(bookingId),
  });

  if (!bookingId) return null;

  return (
    <div className={styles.overlay} role="dialog" aria-modal="true" aria-label="Hóa đơn đặt sân">
      <div className={styles.sheet}>
        <div className={styles.topBar}>
          <div className={styles.topTitle}>
            <ReceiptText size={20} />
            <span>Hóa đơn đặt sân</span>
          </div>
          <div className={styles.topActions}>
            {invoice && (
              <button
                type="button"
                className={styles.printBtn}
                onClick={() => window.print()}
              >
                <Printer size={16} /> In / Xuất Bill
              </button>
            )}
            <button type="button" className={styles.closeBtn} onClick={onClose} aria-label="Đóng">
              <X size={20} />
            </button>
          </div>
        </div>

        <div className={styles.body}>
          {isLoading && <p className={styles.stateText}>Đang tải hóa đơn...</p>}
          {isError && <p className={styles.errorText}>Không thể tải thông tin hóa đơn.</p>}
          {invoice && (
            <div className={styles.printable}>
              <div className={styles.venueHeader}>
                <h3 className={styles.venueName}>{invoice.venueName}</h3>
                <p className={styles.venueMeta}>{invoice.venueAddress}</p>
                {invoice.venuePhone && <p className={styles.venueMeta}>SĐT sân: {invoice.venuePhone}</p>}
              </div>

              <div className={styles.divider} />

              <div className={styles.metaGrid}>
                <div className={styles.metaRow}>
                  <span className={styles.metaLabel}>Mã đơn</span>
                  <span className={styles.metaValue}>#{invoice.orderNumber || invoice.bookingId.slice(0, 8)}</span>
                </div>
                <div className={styles.metaRow}>
                  <span className={styles.metaLabel}>Trạng thái</span>
                  <span className={styles.metaValue}>{invoice.status}</span>
                </div>
                <div className={styles.metaRow}>
                  <span className={styles.metaLabel}>Khách hàng (Bill)</span>
                  <span className={styles.metaValue}>{invoice.customerName}</span>
                </div>
                <div className={styles.metaRow}>
                  <span className={styles.metaLabel}>Số điện thoại</span>
                  <span className={styles.metaValue}>{invoice.customerPhone || '—'}</span>
                </div>
                <div className={styles.metaRow}>
                  <span className={styles.metaLabel}>Sân & khung giờ</span>
                  <span className={styles.metaValue}>
                    {invoice.courtName} • {formatTimeShort(invoice.startTime)} - {formatTimeShort(invoice.endTime)} ({formatDateShort(invoice.startTime)})
                  </span>
                </div>
                {invoice.note && (
                  <div className={styles.metaRow}>
                    <span className={styles.metaLabel}>Ghi chú</span>
                    <span className={styles.metaValue}>{invoice.note}</span>
                  </div>
                )}
                {invoice.cancelReason && (
                  <div className={styles.cancelBox}>
                    <strong>Lý do hủy:</strong> {invoice.cancelReason}
                  </div>
                )}
              </div>

              <div className={styles.divider} />

              <div className={styles.sectionTitle}>1. Tiền sân</div>
              <div className={styles.priceRow}>
                <span>Giá gốc</span>
                <span>{formatVnd(invoice.basePrice)}</span>
              </div>
              {invoice.discountAmount > 0 && (
                <div className={styles.priceRow}>
                  <span>Giảm giá / Voucher</span>
                  <span>-{formatVnd(invoice.discountAmount)}</span>
                </div>
              )}
              <div className={styles.priceRowStrong}>
                <span>Thành tiền sân</span>
                <span>{formatVnd(invoice.courtAmount)}</span>
              </div>

              <div className={styles.divider} />

              <div className={styles.sectionTitle}>2. Dịch vụ & Đồ uống (POS)</div>
              {invoice.posItems.length === 0 ? (
                <p className={styles.emptyPos}>Chưa phát sinh dịch vụ POS kèm theo đơn này.</p>
              ) : (
                <div className={styles.posList}>
                  {invoice.posItems.map((item, idx) => (
                    <div key={`${item.posOrderId}-${idx}`} className={styles.priceRow}>
                      <span>
                        {item.productName} x{item.quantity} ({item.orderStatus})
                      </span>
                      <span>{formatVnd(item.lineTotal)}</span>
                    </div>
                  ))}
                  <div className={styles.priceRowStrong}>
                    <span>Tổng dịch vụ POS</span>
                    <span>{formatVnd(invoice.posAmount)}</span>
                  </div>
                </div>
              )}

              <div className={styles.totalBar}>
                <span>TỔNG CỘNG</span>
                <span>{formatVnd(invoice.grandTotal)}</span>
              </div>

              {invoice.receiptUrl && (
                <div className={styles.receiptSection}>
                  <div className={styles.sectionTitle}>Ảnh xác nhận chuyển khoản</div>
                  <a href={invoice.receiptUrl} target="_blank" rel="noopener noreferrer">
                    <img src={invoice.receiptUrl} alt="Ảnh chuyển khoản" className={styles.receiptImg} />
                  </a>
                </div>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
