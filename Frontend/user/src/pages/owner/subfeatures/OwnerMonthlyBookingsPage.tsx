import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Calendar, Plus } from 'lucide-react';
import OwnerLayout from '../OwnerLayout';
import MonthDateMultiPicker from '../../../components/owner/MonthDateMultiPicker';
import { useActiveOwnerVenue } from '../../../hooks/useActiveOwnerVenue';
import { useCourts } from '../../../hooks/queries/useOwnerQueries';
import { ownerOperationsService } from '../../../services/ownerOperationsService';
import { useToast } from '../../../context/ToastContext';
import { getApiErrorMessage } from '../../../types';
import styles from './OwnerSubFeature.module.css';

const DAY_OPTIONS = [
  { value: 1, label: 'T2' },
  { value: 2, label: 'T3' },
  { value: 3, label: 'T4' },
  { value: 4, label: 'T5' },
  { value: 5, label: 'T6' },
  { value: 6, label: 'T7' },
  { value: 0, label: 'CN' },
];

const formatVnd = (n: number) => `${new Intl.NumberFormat('vi-VN').format(n)} đ`;

export default function OwnerMonthlyBookingsPage() {
  const { toast } = useToast();
  const queryClient = useQueryClient();
  const { venueId } = useActiveOwnerVenue();
  const { data: courts = [] } = useCourts(venueId);

  const { data: contracts = [], isLoading } = useQuery({
    queryKey: ['owner', 'monthly-contracts', venueId],
    queryFn: () => ownerOperationsService.getMonthlyContracts(venueId),
    enabled: Boolean(venueId),
  });

  const [courtId, setCourtId] = useState('');
  const [customerName, setCustomerName] = useState('');
  const [customerPhone, setCustomerPhone] = useState('');
  const [selectedDates, setSelectedDates] = useState<string[]>([]);
  const [startHour, setStartHour] = useState('18:00');
  const [endHour, setEndHour] = useState('20:00');
  const [totalPrice, setTotalPrice] = useState(2000000);
  const [note, setNote] = useState('');

  const effectiveCourtId = courtId || courts[0]?.id || '';

  const createMutation = useMutation({
    mutationFn: () => {
      const sorted = [...selectedDates].sort();
      return ownerOperationsService.createMonthlyContract(venueId, {
        courtId: effectiveCourtId,
        customerName,
        customerPhone,
        daysOfWeek: [],
        selectedDates: sorted,
        startHour,
        endHour,
        startDate: sorted[0] ?? new Date().toISOString().slice(0, 10),
        endDate: sorted[sorted.length - 1] ?? new Date().toISOString().slice(0, 10),
        totalPrice: Number(totalPrice),
        note: note.trim() || undefined,
        status: 'PENDING',
      });
    },
    onSuccess: (created) => {
      toast.success(`Đã tạo đơn cố định và tự động khóa ${created.generatedBookingsCount} buổi lẻ trên lịch!`);
      setCustomerName('');
      setCustomerPhone('');
      setSelectedDates([]);
      setNote('');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'monthly-contracts', venueId] });
      void queryClient.invalidateQueries({ queryKey: ['bookings'] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const statusMutation = useMutation({
    mutationFn: ({ id, status, cancelReason }: { id: string; status: string; cancelReason?: string }) =>
      ownerOperationsService.updateMonthlyContractStatus(venueId, id, status, cancelReason),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái đơn cố định.');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'monthly-contracts', venueId] });
      void queryClient.invalidateQueries({ queryKey: ['bookings'] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!effectiveCourtId || !customerName.trim() || !customerPhone.trim()) return;
    if (selectedDates.length === 0) {
      toast.warning('Vui lòng chọn ít nhất 1 ngày trên lịch tháng!');
      return;
    }
    createMutation.mutate();
  };

  return (
    <OwnerLayout title="Quản lý Đơn tháng" showSystemHeader={true}>
      <div className={styles.wrapper}>
        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Plus size={18} /> Tạo hợp đồng đặt cố định theo tháng
          </h3>
          <form className={styles.formStack} onSubmit={handleSubmit}>
            <div className={styles.grid2}>
              <input
                className={styles.input}
                placeholder="Tên khách / CLB"
                value={customerName}
                onChange={(e) => setCustomerName(e.target.value)}
                required
              />
              <input
                className={styles.input}
                placeholder="Số điện thoại"
                value={customerPhone}
                onChange={(e) => setCustomerPhone(e.target.value)}
                required
              />
            </div>

            <div>
              <label className={styles.label}>Chọn sân con</label>
              <select
                className={styles.select}
                value={effectiveCourtId}
                onChange={(e) => setCourtId(e.target.value)}
              >
                {courts.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.courtName} ({c.sportType})
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className={styles.label}>
                Chọn các ngày đặt cố định trong tháng (mỗi ngày sinh thành 1 đơn lẻ liên kết theo SĐT)
              </label>
              <MonthDateMultiPicker selectedDates={selectedDates} onChange={setSelectedDates} />
            </div>

            <div className={styles.grid2}>
              <div>
                <label className={styles.label}>Giờ bắt đầu</label>
                <input className={styles.input} type="time" value={startHour} onChange={(e) => setStartHour(e.target.value)} />
              </div>
              <div>
                <label className={styles.label}>Giờ kết thúc</label>
                <input className={styles.input} type="time" value={endHour} onChange={(e) => setEndHour(e.target.value)} />
              </div>
            </div>

            <div className={styles.grid2}>
              <div>
                <label className={styles.label}>Tổng giá trị đơn cố định (đ)</label>
                <input
                  className={styles.input}
                  type="number"
                  min={0}
                  value={totalPrice}
                  onChange={(e) => setTotalPrice(Number(e.target.value))}
                />
              </div>
              <div>
                <label className={styles.label}>Ghi chú bill</label>
                <input
                  className={styles.input}
                  type="text"
                  placeholder="VD: CLB cố định tháng 12"
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                />
              </div>
            </div>

            <button
              type="submit"
              className={styles.primaryBtn}
              disabled={createMutation.isPending || !effectiveCourtId || selectedDates.length === 0}
            >
              {createMutation.isPending
                ? 'Đang tạo & khóa lịch...'
                : `Tạo đơn cố định (${selectedDates.length} buổi)`}
            </button>
          </form>
        </div>

        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Calendar size={18} /> Hợp đồng đang quản lý ({contracts.length})
          </h3>
          {isLoading ? (
            <div className={styles.emptyState}>Đang tải danh sách hợp đồng...</div>
          ) : contracts.length === 0 ? (
            <div className={styles.emptyState}>Chưa có hợp đồng tháng nào.</div>
          ) : (
            <div className={styles.list}>
              {contracts.map((c) => {
                const dayLabels = c.daysOfWeek
                  .map((d) => DAY_OPTIONS.find((x) => x.value === d)?.label)
                  .filter(Boolean)
                  .join(', ');
                return (
                  <div key={c.id} className={styles.rowItem}>
                    <div>
                      <div className={styles.itemTitle}>
                        {c.customerName} ({c.customerPhone}){' '}
                        <span
                          className={
                            c.status === 'PAID'
                              ? styles.badgeActive
                              : c.status === 'CANCELLED'
                                ? styles.badgeDanger
                                : styles.badgeWarn
                          }
                        >
                          {c.status === 'PAID' ? 'Đã thanh toán' : c.status === 'CANCELLED' ? 'Đã hủy' : 'Chờ thanh toán'}
                        </span>{' '}
                        <span className={c.isLinkedAccount ? styles.badgeActive : styles.badgeWarn}>
                          {c.isLinkedAccount ? 'Đã liên kết TK' : 'Chưa có TK'}
                        </span>
                      </div>
                      <div className={styles.itemMeta}>
                        {c.courtName} • {dayLabels} ({c.startHour} - {c.endHour}) • {c.generatedBookingsCount} buổi đã khóa
                      </div>
                      <div className={styles.itemMeta}>
                        {new Date(c.startDate).toLocaleDateString('vi-VN')} →{' '}
                        {new Date(c.endDate).toLocaleDateString('vi-VN')} • <strong>{formatVnd(c.totalPrice)}</strong>
                      </div>
                    </div>
                    {c.status !== 'CANCELLED' && (
                      <div className={styles.actionsRow}>
                        {c.status === 'PENDING' && (
                          <button
                            type="button"
                            className={styles.primaryBtn}
                            onClick={() => statusMutation.mutate({ id: c.id, status: 'PAID' })}
                          >
                            Xác nhận thu tiền
                          </button>
                        )}
                        <button
                          type="button"
                          className={styles.dangerBtn}
                          onClick={() => statusMutation.mutate({ id: c.id, status: 'CANCELLED' })}
                        >
                          Hủy
                        </button>
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          )}
        </div>
      </div>
    </OwnerLayout>
  );
}
