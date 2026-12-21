import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Ticket, Trash2 } from 'lucide-react';
import OwnerLayout from '../OwnerLayout';
import { useActiveOwnerVenue } from '../../../hooks/useActiveOwnerVenue';
import { ownerOperationsService } from '../../../services/ownerOperationsService';
import { useToast } from '../../../context/ToastContext';
import { getApiErrorMessage } from '../../../types';
import styles from './OwnerSubFeature.module.css';

export default function OwnerVouchersPage() {
  const { toast } = useToast();
  const queryClient = useQueryClient();
  const { venueId } = useActiveOwnerVenue();

  const { data: vouchers = [], isLoading } = useQuery({
    queryKey: ['owner', 'vouchers', venueId],
    queryFn: () => ownerOperationsService.getVouchers(venueId),
    enabled: Boolean(venueId),
  });

  const [code, setCode] = useState('');
  const [discountPercent, setDiscountPercent] = useState(10);
  const [maxUse, setMaxUse] = useState(50);
  const [expiryDate, setExpiryDate] = useState(() => {
    const d = new Date();
    d.setMonth(d.getMonth() + 1);
    return d.toISOString().slice(0, 10);
  });

  const createMutation = useMutation({
    mutationFn: () =>
      ownerOperationsService.createVoucher(venueId, {
        code,
        discountPercent: Number(discountPercent),
        maxUse: Number(maxUse),
        expiryDate,
      }),
    onSuccess: () => {
      toast.success('Tạo mã giảm giá thành công!');
      setCode('');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'vouchers', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const toggleMutation = useMutation({
    mutationFn: (voucherId: string) => ownerOperationsService.toggleVoucher(venueId, voucherId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['owner', 'vouchers', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const deleteMutation = useMutation({
    mutationFn: (voucherId: string) => ownerOperationsService.deleteVoucher(venueId, voucherId),
    onSuccess: () => {
      toast.success('Đã xóa mã giảm giá.');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'vouchers', venueId] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!code.trim()) return;
    createMutation.mutate();
  };

  return (
    <OwnerLayout title="Quản lý Voucher" showSystemHeader={true}>
      <div className={styles.wrapper}>
        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Plus size={18} /> Phát hành mã giảm giá mới
          </h3>
          <form className={styles.formStack} onSubmit={handleSubmit}>
            <input
              className={styles.input}
              placeholder="Mã voucher (VD: GIOVANG20)"
              value={code}
              onChange={(e) => setCode(e.target.value.toUpperCase())}
              required
            />
            <div className={styles.grid3}>
              <div>
                <label className={styles.label}>Giảm (%)</label>
                <input
                  className={styles.input}
                  type="number"
                  min={1}
                  max={100}
                  value={discountPercent}
                  onChange={(e) => setDiscountPercent(Number(e.target.value))}
                />
              </div>
              <div>
                <label className={styles.label}>Lượt tối đa</label>
                <input
                  className={styles.input}
                  type="number"
                  min={1}
                  value={maxUse}
                  onChange={(e) => setMaxUse(Number(e.target.value))}
                />
              </div>
              <div>
                <label className={styles.label}>Hạn sử dụng</label>
                <input
                  className={styles.input}
                  type="date"
                  value={expiryDate}
                  onChange={(e) => setExpiryDate(e.target.value)}
                />
              </div>
            </div>
            <button type="submit" className={styles.primaryBtn} disabled={createMutation.isPending}>
              {createMutation.isPending ? 'Đang tạo...' : 'Tạo Voucher'}
            </button>
          </form>
        </div>

        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Ticket size={18} /> Danh sách mã giảm giá ({vouchers.length})
          </h3>
          {isLoading ? (
            <div className={styles.emptyState}>Đang tải voucher...</div>
          ) : vouchers.length === 0 ? (
            <div className={styles.emptyState}>Chưa có mã giảm giá nào.</div>
          ) : (
            <div className={styles.list}>
              {vouchers.map((v) => (
                <div key={v.id} className={styles.rowItem}>
                  <div>
                    <div className={styles.itemTitle}>
                      {v.code} • Giảm {v.discountPercent}%{' '}
                      <span className={v.status === 'ACTIVE' && !v.isExpired ? styles.badgeActive : styles.badgeWarn}>
                        {v.isExpired ? 'Hết hạn' : v.status === 'ACTIVE' ? 'Đang chạy' : 'Tạm tắt'}
                      </span>
                    </div>
                    <div className={styles.itemMeta}>
                      Đã dùng: {v.usedCount}/{v.maxUse} • HSD: {new Date(v.expiryDate).toLocaleDateString('vi-VN')}
                    </div>
                  </div>
                  <div className={styles.actionsRow}>
                    <button
                      type="button"
                      className={styles.secondaryBtn}
                      onClick={() => toggleMutation.mutate(v.id)}
                    >
                      {v.status === 'ACTIVE' ? 'Tắt' : 'Bật'}
                    </button>
                    <button
                      type="button"
                      className={styles.dangerBtn}
                      onClick={() => deleteMutation.mutate(v.id)}
                    >
                      <Trash2 size={13} />
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </OwnerLayout>
  );
}
