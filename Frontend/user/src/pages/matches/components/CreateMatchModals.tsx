import type { ComponentProps } from 'react';
import MatchCard2 from '../../../components/matches/MatchCard2';

type MatchCardPreviewData = ComponentProps<typeof MatchCard2>['match'];

interface CreateMatchModalsProps {
  showPreview: boolean;
  onClosePreview: () => void;
  previewMatchData: MatchCardPreviewData;
  showClearConfirm: boolean;
  onCloseClearConfirm: () => void;
  onConfirmClear: () => void;
}

export default function CreateMatchModals({
  showPreview,
  onClosePreview,
  previewMatchData,
  showClearConfirm,
  onCloseClearConfirm,
  onConfirmClear,
}: CreateMatchModalsProps) {
  return (
    <>
      {showPreview && (
        <div className="modal-overlay" onClick={onClosePreview}>
          <div className="modal-content" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3 className="modal-title">XEM TRƯỚC THẺ KÈO ĐẤU</h3>
              <button type="button" className="modal-close-btn" onClick={onClosePreview}>
                &times;
              </button>
            </div>
            <div className="modal-body">
              <MatchCard2 match={previewMatchData} onJoin={() => {}} onClick={() => {}} />
            </div>
            <div className="modal-footer">
              <button type="button" onClick={onClosePreview} className="modal-btn-cancel">
                Đóng xem trước
              </button>
            </div>
          </div>
        </div>
      )}

      {showClearConfirm && (
        <div className="modal-overlay" onClick={onCloseClearConfirm}>
          <div className="modal-content" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3 className="modal-title">Xác nhận xóa hết dữ liệu</h3>
              <button type="button" className="modal-close-btn" onClick={onCloseClearConfirm}>
                &times;
              </button>
            </div>
            <div className="modal-body">
              <p>
                Bạn có chắc chắn muốn xóa toàn bộ thông tin đã nhập trong form? Hành động này không
                thể hoàn tác.
              </p>
            </div>
            <div className="modal-footer">
              <button type="button" onClick={onCloseClearConfirm} className="modal-btn-cancel">
                Hủy bỏ
              </button>
              <button type="button" onClick={onConfirmClear} className="modal-btn-confirm">
                Xác nhận xóa
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
