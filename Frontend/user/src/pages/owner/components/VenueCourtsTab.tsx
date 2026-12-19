import { useState } from 'react';
import { Check, Edit2, Plus, X } from 'lucide-react';
import { useToast } from '../../../context/ToastContext';
import { useAddCourt, useUpdateCourt } from '../../../hooks/mutations/useOwnerMutations';
import type { CourtDto, OwnerVenueDto } from '../../../types/venue';
import styles from './VenueCourtsTab.module.css';

interface VenueCourtsTabProps {
  venueId: string;
  venue: OwnerVenueDto;
  courts: CourtDto[] | undefined;
  loadingCourts: boolean;
}

export default function VenueCourtsTab({
  venueId,
  venue,
  courts,
  loadingCourts,
}: VenueCourtsTabProps) {
  const { toast } = useToast();
  const addCourtMutation = useAddCourt();
  const updateCourtMutation = useUpdateCourt();

  const [newCourtName, setNewCourtName] = useState('');
  const [editingCourtId, setEditingCourtId] = useState<string | null>(null);
  const [editCourtName, setEditCourtName] = useState('');
  const [editCourtStatus, setEditCourtStatus] = useState<'AVAILABLE' | 'MAINTENANCE'>('AVAILABLE');

  const handleAddCourt = async () => {
    if (!newCourtName.trim()) return;

    if (courts && courts.length >= venue.venueScale) {
      const confirmAdd = window.confirm(
        `Cơ sở của bạn ban đầu chỉ đăng ký ${venue.venueScale} sân. Bạn có chắc chắn muốn thêm sân mới và cập nhật lại quy mô không?`
      );
      if (!confirmAdd) return;
    }

    try {
      await addCourtMutation.mutateAsync({
        venueId,
        data: { courtName: newCourtName, status: 'AVAILABLE' },
      });
      setNewCourtName('');
      toast.success('Đã thêm sân con mới!');
    } catch (error) {
      console.error(error);
      toast.error('Lỗi thêm sân con.');
    }
  };

  const handleAutoInitCourts = async () => {
    if (!courts || courts.length !== 0) return;
    const confirmInit = window.confirm(
      `Bạn có muốn tự động khởi tạo ${venue.venueScale} sân mẫu không?`
    );
    if (!confirmInit) return;

    try {
      for (let i = 1; i <= venue.venueScale; i++) {
        await addCourtMutation.mutateAsync({
          venueId,
          data: { courtName: `Sân ${i}`, status: 'AVAILABLE' },
        });
      }
      toast.success(`Đã khởi tạo ${venue.venueScale} sân con!`);
    } catch (error) {
      console.error(error);
      toast.error('Có lỗi khi khởi tạo tự động.');
    }
  };

  const handleUpdateCourt = async (courtId: string) => {
    if (!editCourtName.trim()) return;
    try {
      await updateCourtMutation.mutateAsync({
        venueId,
        courtId,
        data: { courtName: editCourtName, status: editCourtStatus },
      });
      setEditingCourtId(null);
      toast.success('Đã cập nhật thông tin sân con!');
    } catch (error) {
      console.error(error);
      toast.error('Lỗi cập nhật sân con.');
    }
  };

  const startEditCourt = (court: CourtDto) => {
    setEditingCourtId(court.id);
    setEditCourtName(court.courtName);
    setEditCourtStatus(court.status === 'MAINTENANCE' ? 'MAINTENANCE' : 'AVAILABLE');
  };

  return (
    <div className="admin-section">
      <div className={styles.headerRow}>
        <h2 className={`admin-section-title ${styles.sectionTitle}`}>Quản lý Sân con</h2>
        <div className={styles.addControls}>
          <input
            type="text"
            placeholder="Tên sân mới (VD: Sân 1)"
            value={newCourtName}
            onChange={(e) => setNewCourtName(e.target.value)}
            className={styles.newCourtInput}
          />
          <button
            type="button"
            className={`admin-btn-primary ${styles.addBtn}`}
            onClick={handleAddCourt}
            disabled={addCourtMutation.isPending}
          >
            <Plus size={16} /> Thêm sân
          </button>
        </div>
      </div>

      {courts?.length === 0 && (
        <div className={styles.emptyInitBanner}>
          <div>
            <h4 className={styles.emptyInitTitle}>Chưa có sân nào</h4>
            <p className={styles.emptyInitDesc}>
              Bạn đã đăng ký quy mô {venue.venueScale} sân. Bạn có thể tự động tạo các sân mẫu này.
            </p>
          </div>
          <button type="button" onClick={handleAutoInitCourts} className={styles.initBtn}>
            Khởi tạo {venue.venueScale} sân
          </button>
        </div>
      )}

      {loadingCourts ? (
        <p>Đang tải danh sách sân...</p>
      ) : (
        <table className="admin-table">
          <thead>
            <tr>
              <th>Tên sân</th>
              <th>Trạng thái</th>
              <th className={styles.alignRight}>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {courts?.map((court) => (
              <tr key={court.id}>
                <td>
                  {editingCourtId === court.id ? (
                    <input
                      type="text"
                      value={editCourtName}
                      onChange={(e) => setEditCourtName(e.target.value)}
                      className={styles.inlineInput}
                    />
                  ) : (
                    <strong>{court.courtName}</strong>
                  )}
                </td>
                <td>
                  {editingCourtId === court.id ? (
                    <select
                      value={editCourtStatus}
                      onChange={(e) =>
                        setEditCourtStatus(e.target.value as 'AVAILABLE' | 'MAINTENANCE')
                      }
                      className={styles.inlineInput}
                    >
                      <option value="AVAILABLE">Hoạt động (AVAILABLE)</option>
                      <option value="MAINTENANCE">Bảo trì (MAINTENANCE)</option>
                    </select>
                  ) : (
                    <span
                      className={`admin-status-badge ${
                        court.status === 'AVAILABLE'
                          ? 'admin-status-badge--success'
                          : 'admin-status-badge--warning'
                      }`}
                    >
                      {court.status === 'AVAILABLE' ? 'Hoạt động' : 'Đang bảo trì'}
                    </span>
                  )}
                </td>
                <td className={styles.alignRight}>
                  {editingCourtId === court.id ? (
                    <>
                      <button
                        type="button"
                        aria-label="Lưu sân con"
                        onClick={() => handleUpdateCourt(court.id)}
                        className={styles.iconBtnSave}
                      >
                        <Check size={18} />
                      </button>
                      <button
                        type="button"
                        aria-label="Hủy sửa sân con"
                        onClick={() => setEditingCourtId(null)}
                        className={styles.iconBtnCancel}
                      >
                        <X size={18} />
                      </button>
                    </>
                  ) : (
                    <button
                      type="button"
                      aria-label={`Sửa ${court.courtName}`}
                      onClick={() => startEditCourt(court)}
                      className={styles.iconBtnEdit}
                    >
                      <Edit2 size={16} />
                    </button>
                  )}
                </td>
              </tr>
            ))}
            {courts?.length === 0 && (
              <tr>
                <td colSpan={3} className={styles.emptyCell}>
                  Chưa có sân con nào. Vui lòng thêm sân.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      )}
    </div>
  );
}
