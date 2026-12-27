import { ChevronRight, BellRing, Globe, RectangleEllipsis, LogOut, ArrowRightLeft } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import SubPageHeader from '../../components/common/SubPageHeader';
import LanguageSelectModal from '../../components/common/LanguageSelectModal';
import { logoutSession } from '../../utils/auth';

export default function SettingsPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [isLogoutPopupOpen, setIsLogoutPopupOpen] = useState(false);
  const [isLangModalOpen, setIsLangModalOpen] = useState(false);

  const handleLogout = async () => {
    await logoutSession();
    queryClient.clear();
    navigate('/account');
  };

  return (
    <div className="settings-page-wrapper">
      <SubPageHeader title="Cài đặt" />

      <div className="settings-content">
        <button type="button" className="settings-menu-item settings-menu-item-btn" onClick={() => navigate('/notifications')}>
          <div className="settings-menu-icon-container">
            <BellRing size={18} className="settings-icon" />
          </div>
          <span className="settings-menu-text">Cài đặt thông báo</span>
          <ChevronRight className="settings-chevron" size={16} strokeWidth={1.5} />
        </button>

        <button type="button" className="settings-menu-item settings-menu-item-btn" onClick={() => setIsLangModalOpen(true)}>
          <div className="settings-menu-icon-container">
            <Globe size={18} className="settings-icon" />
          </div>
          <span className="settings-menu-text">Ngôn ngữ - Tiếng Việt</span>
          <ChevronRight className="settings-chevron" size={16} strokeWidth={1.5} />
        </button>

        <button type="button" className="settings-menu-item settings-menu-item-btn" onClick={() => navigate('/settings/change-password')}>
          <div className="settings-menu-icon-container">
            <RectangleEllipsis size={18} className="settings-icon" />
          </div>
          <span className="settings-menu-text">Đổi mật khẩu</span>
          <ChevronRight className="settings-chevron" size={16} strokeWidth={1.5} />
        </button>

        <button type="button" className="settings-menu-item settings-menu-item-btn" onClick={() => setIsLogoutPopupOpen(true)}>
          <div className="settings-menu-icon-container">
            <LogOut size={18} className="settings-icon" />
          </div>
          <span className="settings-menu-text">Đăng xuất tài khoản</span>
          <ChevronRight className="settings-chevron" size={16} strokeWidth={1.5} />
        </button>

        <button type="button" className="settings-menu-item settings-menu-item-btn" onClick={() => navigate('/owner/onboarding')}>
          <div className="settings-menu-icon-container">
            <ArrowRightLeft size={18} className="settings-owner-accent" />
          </div>
          <span className="settings-menu-text settings-owner-text">Dành cho Chủ sân</span>
          <ChevronRight size={16} strokeWidth={1.5} className="settings-owner-accent" />
        </button>
      </div>

      {/* Logout Confirmation Popup */}
      {isLogoutPopupOpen && (
        <div className="logout-popup-overlay">
          <div className="logout-popup-card">
            <h3 className="logout-popup-title">Đăng xuất</h3>
            <p className="logout-popup-desc">Bạn có chắc chắn muốn đăng xuất khỏi tài khoản?</p>
            <div className="logout-popup-actions">
              <button 
                className="logout-btn-cancel"
                onClick={() => setIsLogoutPopupOpen(false)}
              >
                Hủy
              </button>
              <button 
                className="logout-btn-confirm"
                onClick={handleLogout}
              >
                Đăng xuất
              </button>
            </div>
          </div>
        </div>
      )}
      <LanguageSelectModal isOpen={isLangModalOpen} onClose={() => setIsLangModalOpen(false)} />
    </div>
  );
}
