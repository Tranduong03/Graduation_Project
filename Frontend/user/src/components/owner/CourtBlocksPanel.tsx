import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Lock, Trash2 } from 'lucide-react';
import { ownerService } from '../../services/ownerService';
import { useCourts } from '../../hooks/queries/useOwnerQueries';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage } from '../../types';
import { formatDateShort, formatTimeShort } from '../../utils/time';
import styles from './CourtBlocksPanel.module.css';

interface CourtBlocksPanelProps {
  venueId: string;
}

export default function CourtBlocksPanel({ venueId }: CourtBlocksPanelProps) {
  const { toast } = useToast();
  const queryClient = useQueryClient();
  const { data: courts = [] } = useCourts(venueId);

  const { data: blocks = [], isLoading } = useQuery({
    queryKey: ['owner', 'court-blocks', venueId],
    queryFn: () => ownerService.getCourtBlocks(venueId),
    enabled: Boolean(venueId),
  });

  const [courtId, setCourtId] = useState<string>('');
  const [blockDate, setBlockDate] = useState<string>(() => new Date().toISOString().slice(0, 10));
  const [startHour, setStartHour] = useState<string>('18:00');
  const [endHour, setEndHour] = useState<string>('20:00');
  const [blockType, setBlockType] = useState<string>('MAINTENANCE');
  const [reason, setReason] = useState<string>('');

  const createMutation = useMutation({
    mutationFn: () =>
      ownerService.createCourtBlock(venueId, {
        courtId: courtId || null,
        startTime: `${blockDate}T${startHour}:00`,
        endTime: `${blockDate}T${endHour}:00`,
        blockType,
        reason: reason.trim() || undefined,
      }),
    onSuccess: () => {
      toast.success('Đã khóa khung giờ sân thành công.');
      setReason('');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'court-blocks', venueId] });
      void queryClient.invalidateQueries({ queryKey: ['bookings'] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const deleteMutation = useMutation({
    mutationFn: (blockId: string) => ownerService.deleteCourtBlock(venueId, blockId),
    onSuccess: () => {
      toast.success('Đã mở khóa khung giờ.');
      void queryClient.invalidateQueries({ queryKey: ['owner', 'court-blocks', venueId] });
      void queryClient.invalidateQueries({ queryKey: ['bookings'] });
    },
    onError: (err) => toast.error(getApiErrorMessage(err)),
  });

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!blockDate || !startHour || !endHour) return;
    createMutation.mutate();
  };

  return (
    <div className={styles.card}>
      <h2 className={`admin-section-title ${styles.header}`}>
        <Lock size={20} color="#dc2626" /> Chủ động khóa sân / khóa khung giờ
      </h2>
      <p className={styles.hint}>
        Khung giờ bị khóa sẽ tự động đóng trên lưới đặt lịch realtime và không tính vào doanh thu.
      </p>

      <form className={styles.form} onSubmit={handleSubmit}>
        <div className={styles.grid}>
          <div className={styles.field}>
            <label className={styles.label}>Phạm vi khóa</label>
            <select className={styles.input} value={courtId} onChange={(e) => setCourtId(e.target.value)}>
              <option value="">Toàn bộ cơ sở</option>
              {courts.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.courtName} ({c.sportType})
                </option>
              ))}
            </select>
          </div>

          <div className={styles.field}>
            <label className={styles.label}>Loại khóa</label>
            <select className={styles.input} value={blockType} onChange={(e) => setBlockType(e.target.value)}>
              <option value="MAINTENANCE">Bảo trì / Sửa chữa</option>
              <option value="EVENT">Giải đấu / Sự kiện</option>
              <option value="PRIVATE">Sử dụng nội bộ</option>
              <option value="OTHER">Khác</option>
            </select>
          </div>

          <div className={styles.field}>
            <label className={styles.label}>Ngày</label>
            <input
              type="date"
              className={styles.input}
              value={blockDate}
              onChange={(e) => setBlockDate(e.target.value)}
              required
            />
          </div>

          <div className={styles.timePair}>
            <div className={styles.field}>
              <label className={styles.label}>Từ giờ</label>
              <input
                type="time"
                className={styles.input}
                value={startHour}
                onChange={(e) => setStartHour(e.target.value)}
                required
              />
            </div>
            <div className={styles.field}>
              <label className={styles.label}>Đến giờ</label>
              <input
                type="time"
                className={styles.input}
                value={endHour}
                onChange={(e) => setEndHour(e.target.value)}
                required
              />
            </div>
          </div>
        </div>

        <div className={styles.reasonRow}>
          <input
            type="text"
            className={styles.input}
            placeholder="Lý do khóa (VD: Thay đèn LED sân 1, giải nội bộ CLB...)"
            value={reason}
            onChange={(e) => setReason(e.target.value)}
          />
          <button type="submit" className={styles.submitBtn} disabled={createMutation.isPending}>
            <Lock size={15} /> {createMutation.isPending ? 'Đang khóa...' : 'Khóa khung giờ'}
          </button>
        </div>
      </form>

      <div className={styles.list}>
        {isLoading ? (
          <p className={styles.empty}>Đang tải danh sách khung giờ khóa...</p>
        ) : blocks.length === 0 ? (
          <p className={styles.empty}>Hiện chưa có khung giờ nào bị khóa.</p>
        ) : (
          blocks.map((b) => (
            <div key={b.id} className={styles.item}>
              <div className={styles.itemInfo}>
                <div className={styles.itemTitle}>
                  {b.courtName} • {formatDateShort(b.startTime)} ({formatTimeShort(b.startTime)} - {formatTimeShort(b.endTime)})
                </div>
                <div className={styles.itemMeta}>
                  Loại: {b.blockType}
                  {b.reason ? ` — ${b.reason}` : ''}
                </div>
              </div>
              <button
                type="button"
                className={styles.deleteBtn}
                onClick={() => deleteMutation.mutate(b.id)}
                disabled={deleteMutation.isPending}
                aria-label="Mở khóa khung giờ"
              >
                <Trash2 size={15} /> Mở khóa
              </button>
            </div>
          ))
        )}
      </div>
    </div>
  );
}
