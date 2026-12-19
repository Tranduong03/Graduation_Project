import { Check, Edit2, Trash2 } from 'lucide-react';
import { useToast } from '../../context/ToastContext';
import type { useVenuePricingEditor } from '../../hooks/useVenuePricingEditor';
import AddPricingTypeModal from './AddPricingTypeModal';
import ConfirmModal from './ConfirmModal';

type PricingEditorController = ReturnType<typeof useVenuePricingEditor>;

interface VenuePricingEditorProps {
  editor: PricingEditorController;
  onNavigateBack: () => void;
}

export default function VenuePricingEditor({
  editor,
  onNavigateBack,
}: VenuePricingEditorProps) {
  const { toast } = useToast();
  const {
    pricingData,
    activePricingTab,
    setActivePricingTab,
    hasUnsavedChanges,
    isAddModalOpen,
    setIsAddModalOpen,
    isDeleteModalOpen,
    setIsDeleteModalOpen,
    tabToDelete,
    setTabToDelete,
    isBackModalOpen,
    setIsBackModalOpen,
    editGroupRow,
    updateGroupRow,
    saveGroupRow,
    deleteGroupRow,
    addNewGroupRow,
    handleSavePricingGrouped,
    handleAddPricingType,
    handleDeletePricingType,
    handleConfirmDeleteTab,
    handleRenamePricingType,
  } = editor;

  const handleBackClick = () => {
    if (hasUnsavedChanges) {
      setIsBackModalOpen(true);
    } else {
      onNavigateBack();
    }
  };

  return (
    <div className="owner-venue-detail-page">
      <div className="owner-pricing-content">
        <div className="owner-pricing-header">
          <button
            type="button"
            aria-label="Quay lại"
            onClick={handleBackClick}
            className="owner-pricing-back-btn"
          >
            <svg width="24" height="24" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
            </svg>
          </button>
          <span className="owner-pricing-title-text">Chỉnh sửa bảng giá sân</span>
          <button
            type="button"
            aria-label="Xóa loại bảng giá đang chọn"
            onClick={() => handleDeletePricingType(activePricingTab)}
            className="owner-pricing-delete-btn"
          >
            <Trash2 size={15} color="#ef4444" />
          </button>
        </div>

        <div className="owner-pricing-tabs">
          <button
            type="button"
            onClick={() => setIsAddModalOpen(true)}
            className="owner-pricing-tab-btn-dotted"
          >
            Thêm loại sân +
          </button>
          {Object.keys(pricingData).map((sportType) => (
            <button
              type="button"
              key={sportType}
              onClick={() => setActivePricingTab(sportType)}
              className={
                activePricingTab === sportType
                  ? 'owner-pricing-tab-btn-active'
                  : 'owner-pricing-tab-btn-dotted'
              }
            >
              {sportType}
            </button>
          ))}
        </div>

        <div className="owner-pricing-section">
          <div className="owner-pricing-section-title">Sân áp dụng</div>
          <div className="owner-pricing-section-subtitle">Khung giờ bắt buộc</div>
          <button
            type="button"
            onClick={() => toast.info('Chức năng cấu hình khung giờ bắt buộc sẽ sớm khả dụng.')}
            className="owner-pricing-under-card-dotted-btn"
          >
            + Thêm khung giờ
          </button>
        </div>

        <div className="owner-pricing-table-container">
          <div className="owner-pricing-section-title owner-pricing-section-title-margin">Bảng giá</div>

          <div className="owner-pricing-card">
            <div className="owner-pricing-card-header">
              <div className="owner-pricing-card-arrows">
                <span>↑</span>
                <span>↓</span>
              </div>
              <div className="owner-pricing-card-sport-title">Mặc định</div>
              <div className="owner-pricing-card-actions">
                <span
                  role="button"
                  tabIndex={0}
                  title="Chỉnh sửa tên bảng giá này"
                  onClick={() => handleRenamePricingType(activePricingTab)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter' || e.key === ' ') handleRenamePricingType(activePricingTab);
                  }}
                >
                  <Edit2 size={16} color="#475569" />
                </span>
                <span
                  role="button"
                  tabIndex={0}
                  title="Xóa toàn bộ bảng giá này"
                  onClick={() => handleDeletePricingType(activePricingTab)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter' || e.key === ' ') handleDeletePricingType(activePricingTab);
                  }}
                >
                  <Trash2 size={16} color="#ef4444" />
                </span>
              </div>
            </div>

            <div className="owner-pricing-card-notice">
              <span>👤 Đang hiển thị bảng giá với khách chơi</span>
            </div>

            <div className="owner-pricing-table-wrapper">
              <table className="owner-pricing-table">
                <thead>
                  <tr>
                    <th>Khung giờ</th>
                    <th>Cố định</th>
                    <th>Vãng lai</th>
                    <th className="owner-pricing-th-action" />
                    <th className="owner-pricing-th-action" />
                  </tr>
                </thead>
                <tbody>
                  {(pricingData[activePricingTab] || []).map((row, idx) => (
                    <tr key={row.key || idx}>
                      <td>
                        {row.isEditing ? (
                          <div className="owner-pricing-time-inputs-container">
                            <input
                              type="time"
                              value={row.startHour}
                              onChange={(e) => updateGroupRow(idx, 'startHour', e.target.value)}
                              className="owner-pricing-input-time"
                            />
                            <input
                              type="time"
                              value={row.endHour}
                              onChange={(e) => updateGroupRow(idx, 'endHour', e.target.value)}
                              className="owner-pricing-input-time"
                            />
                          </div>
                        ) : (
                          row.timeDisplay
                        )}
                      </td>
                      <td>
                        {row.isEditing ? (
                          <input
                            type="number"
                            value={row.fixedPrice}
                            onChange={(e) => updateGroupRow(idx, 'fixedPrice', Number(e.target.value))}
                            className="owner-pricing-input-number"
                          />
                        ) : (
                          `${(row.fixedPrice || 0).toLocaleString('vi-VN')} đ`
                        )}
                      </td>
                      <td>
                        {row.isEditing ? (
                          <input
                            type="number"
                            value={row.casualPrice}
                            onChange={(e) => updateGroupRow(idx, 'casualPrice', Number(e.target.value))}
                            className="owner-pricing-input-number"
                          />
                        ) : (
                          `${(row.casualPrice || 0).toLocaleString('vi-VN')} đ`
                        )}
                      </td>
                      <td className="owner-pricing-td-action">
                        {row.isEditing ? (
                          <button
                            type="button"
                            aria-label="Lưu dòng này"
                            onClick={() => saveGroupRow(idx)}
                            className="owner-pricing-action-btn"
                            title="Lưu dòng này"
                          >
                            <Check size={18} color="#10b981" />
                          </button>
                        ) : (
                          <button
                            type="button"
                            aria-label="Sửa dòng này"
                            onClick={() => editGroupRow(idx)}
                            className="owner-pricing-action-btn"
                            title="Sửa dòng này"
                          >
                            <Edit2 size={16} color="#2b6139" />
                          </button>
                        )}
                      </td>
                      <td className="owner-pricing-td-action">
                        <button
                          type="button"
                          aria-label="Xóa dòng này"
                          onClick={() => deleteGroupRow(idx)}
                          className="owner-pricing-action-btn"
                          title="Xóa dòng này"
                        >
                          <Trash2 size={18} color="#ef4444" />
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <button
              type="button"
              onClick={addNewGroupRow}
              className="owner-pricing-card-dotted-btn"
            >
              + Thêm khung giờ
            </button>
          </div>

          <button
            type="button"
            onClick={() => toast.info('Chức năng thêm đối tượng sẽ sớm khả dụng.')}
            className="owner-pricing-under-card-dotted-btn"
          >
            + Thêm đối tượng
          </button>
        </div>

        <div className="owner-pricing-save-container">
          <button
            type="button"
            onClick={() => handleSavePricingGrouped(onNavigateBack)}
            className="owner-pricing-save-btn"
          >
            LƯU
          </button>
        </div>
      </div>

      <AddPricingTypeModal
        isOpen={isAddModalOpen}
        onClose={() => setIsAddModalOpen(false)}
        onAdd={handleAddPricingType}
      />
      <ConfirmModal
        isOpen={isDeleteModalOpen}
        onClose={() => {
          setIsDeleteModalOpen(false);
          setTabToDelete('');
        }}
        onConfirm={handleConfirmDeleteTab}
        title="Xóa bảng giá"
        message={`Bạn xác nhận muốn xóa bảng giá "${tabToDelete}".\nThao tác này không thể khôi phục`}
        confirmText="XÓA"
        cancelText="Hủy"
      />
      <ConfirmModal
        isOpen={isBackModalOpen}
        onClose={() => setIsBackModalOpen(false)}
        onConfirm={() => {
          setIsBackModalOpen(false);
          onNavigateBack();
        }}
        title="Thông báo"
        message={`Những thay đổi trước đó chưa được lưu.\nBạn vẫn muốn quay về?`}
        confirmText="OK"
        cancelText="Hủy"
      />
    </div>
  );
}
