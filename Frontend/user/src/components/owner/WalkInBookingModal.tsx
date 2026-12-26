import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { X } from 'lucide-react';
import { bookingService } from '../../services/bookingService';
import { useActiveOwnerVenue } from '../../hooks/useActiveOwnerVenue';
import { useCourts } from '../../hooks/queries/useOwnerQueries';
import { queryKeys } from '../../hooks/queryKeys';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage } from '../../types';
import styles from './WalkInBookingModal.module.css';

interface WalkInBookingModalProps {
  open: boolean;
  onClose: () => void;
}

export default function WalkInBookingModal({ open, onClose }: WalkInBookingModalProps) {
  const { toast } = useToast();
  const queryClient = useQueryClient();
  const { venueId } = useActiveOwnerVenue();
  const { data: courts = [] } = useCourts(venueId);

  const [courtId, setCourtId] = useState('');
  const [bookingDate, setBookingDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [startHour, setStartHour] = useState('18:00');
  const [endHour, setEndHour] = useState('20:00');
  const [customerName, setCustomerName] = useState('');
  const [customerPhone, setCustomerPhone] = useState('');
  const [note, setNote] = useState('');
  const [status, setStatus] = useState<'CONFIRMED' | 'PENDING'>('CONFIRMED');

  const effectiveCourtId = courtId || courts[0]?.id || '';

  const createMutation = useMutation({
    mutationFn: () =>
      bookingService.createOwnerBooking({
        courtId: effectiveCourtId,
        startTime: `${bookingDate}T${startHour}:00`,
        endTime: `${bookingDate}T${endHour}:00`,
        customerName: customerName.trim(),
        customerPhone: customerPhone.trim(),
        note: note.trim() || undefined,
        status,
      }),
    onSuccess: () => {
      toast.success('Đã tạo đơn đặt sân vãng lai và tự động liên kết theo SĐT!');
      setCustomerName('');
      setCustomerPhone('');
      setNote('');
      void queryClient.invalidateQueries({ queryKey: queryKeys.ownerBookings });
      void queryClient.invalidateQueries({ queryKey: queryKeys.ownerStats });
      void queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailabilityAll });
      onClose();
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  if (!open) return null;

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!effectiveCourtId || !customerName.trim() || !customerPhone.trim()) {
      toast.warning('Vui lòng nhập đủ tên khách, SĐT và chọn sân con.');
      return;
    }
    createMutation.mutate();
  };

  return (
    <div className={styles.overlay} role="dialog" aria-modal="true" aria-label="Đặt lịch cho khách vãng lai">
      <form className={styles.dialog} onSubmit={handleSubmit}>
        <div className={styles.header}>
          <h3 className={styles.title}>Đặt lịch cho khách vãng lai</h3>
          <button type="button" className={styles.closeBtn} onClick={onClose} aria-label="Đóng">
            <X size={18} />
          </button>
        </div>

        <p className={styles.hint}>
          Nhập SĐT khách để tự động liên kết đơn về tài khoản SportConnect của khách (kể cả khi khách đăng ký sau).
        </p>

        <div className={styles.field}>
          <label className={styles.label}>Sân con *</label>
          <select className={styles.input} value={effectiveCourtId} onChange={(e) => setCourtId(e.target.value)} required>
            {courts.map((c) => (
              <option key={c.id} value={c.id}>
                {c.courtName} ({c.sportType})
              </option>
            ))}
          </select>
        </div>

        <div className={styles.grid2}>
          <div className={styles.field}>
            <label className={styles.label}>Tên khách trên bill *</label>
            <input
              type="text"
              className={styles.input}
              placeholder="VD: Anh Minh (Zalo)"
              value={customerName}
              onChange={(e) => setCustomerName(e.target.value)}
              required
            />
          </div>
          <div className={styles.field}>
            <label className={styles.label}>Số điện thoại *</label>
            <input
              type="tel"
              className={styles.input}
              placeholder="09xx xxx xxx"
              value={customerPhone}
              onChange={(e) => setCustomerPhone(e.target.value)}
              required
            />
          </div>
        </div>

        <div className={styles.grid3}>
          <div className={styles.field}>
            <label className={styles.label}>Ngày *</label>
            <input type="date" className={styles.input} value={bookingDate} onChange={(e) => setBookingDate(e.target.value)} required />
          </div>
          <div className={styles.field}>
            <label className={styles.label}>Từ giờ *</label>
            <input type="time" className={styles.input} value={startHour} onChange={(e) => setStartHour(e.target.value)} required />
          </div>
          <div className={styles.field}>
            <label className={styles.label}>Đến giờ *</label>
            <input type="time" className={styles.input} value={endHour} onChange={(e) => setEndHour(e.target.value)} required />
          </div>
        </div>

        <div className={styles.grid2}>
          <div className={styles.field}>
            <label className={styles.label}>Trạng thái</label>
            <select
              className={styles.input}
              value={status}
              onChange={(e) => setStatus(e.target.value as 'CONFIRMED' | 'PENDING')}
            >
              <option value="CONFIRMED">Đã xác nhận (tại quầy)</option>
              <option value="PENDING">Chờ thanh toán / duyệt</option>
            </select>
          </div>
          <div className={styles.field}>
            <label className={styles.label}>Ghi chú bill</label>
            <input
              type="text"
              className={styles.input}
              placeholder="VD: Đặt qua Zalo, cọc 50%"
              value={note}
              onChange={(e) => setNote(e.target.value)}
            />
          </div>
        </div>

        <div className={styles.actions}>
          <button type="button" className={styles.cancelBtn} onClick={onClose}>
            Hủy
          </button>
          <button type="submit" className={styles.submitBtn} disabled={createMutation.isPending || !effectiveCourtId}>
            {createMutation.isPending ? 'Đang tạo đơn...' : 'Tạo đơn & khóa lịch'}
          </button>
        </div>
      </form>
    </div>
  );
}
