import { useState } from 'react';
import { createPortal } from 'react-dom';
import './LanguageSelectModal.css';

interface LanguageSelectModalProps {
  isOpen: boolean;
  onClose: () => void;
}

export default function LanguageSelectModal({ isOpen, onClose }: LanguageSelectModalProps) {
  const [showEnglishNotice, setShowEnglishNotice] = useState(false);

  if (!isOpen) return null;

  const handleCloseAll = () => {
    setShowEnglishNotice(false);
    onClose();
  };

  const modalContent = (
    <div onClick={handleCloseAll} className="lang-modal-overlay">
      {showEnglishNotice ? (
        <div
          role="alertdialog"
          aria-modal="true"
          onClick={(e) => e.stopPropagation()}
          className="lang-notice-box"
        >
          <p className="lang-notice-message">Ngôn ngữ Tiếng Anh sẽ sớm cập nhật</p>
          <button type="button" onClick={handleCloseAll} className="lang-notice-confirm-btn">
            Đồng ý
          </button>
        </div>
      ) : (
        <div onClick={(e) => e.stopPropagation()} className="lang-modal-box">
          {/* Vietnamese Option */}
          <button type="button" onClick={handleCloseAll} className="lang-modal-btn">
            <span className="lang-modal-name">Tiếng Việt</span>
          </button>

          {/* Divider */}
          <div className="lang-modal-divider" />

          {/* English Option */}
          <button
            type="button"
            onClick={() => setShowEnglishNotice(true)}
            className="lang-modal-btn"
          >
            <span className="lang-modal-name">English</span>
          </button>
        </div>
      )}
    </div>
  );

  return createPortal(modalContent, document.body);
}
export type { LanguageSelectModalProps };
