import { ChevronRight, GraduationCap, Users, Crown, Settings, Info, ShieldCheck, Sparkles } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import MainLayout from '../../components/layout/MainLayout';
import { useEffect, useState } from 'react';
import { jwtDecode } from 'jwt-decode';
import { ensureValidToken } from '../../utils/auth';
import { useToast } from '../../context/ToastContext';

interface JwtPayload {
  sub: string;
  email: string;
  unique_name: string;
  FullName: string;
  AvatarUrl: string;
  exp: number;
}

export default function MePage() {
  const navigate = useNavigate();
  const { toast } = useToast();
  const [userInfo, setUserInfo] = useState<{name: string, email: string, avatar: string}>({
    name: '',
    email: '',
    avatar: ''
  });

  useEffect(() => {
    const verifyAndLoadUser = async () => {
      const validToken = await ensureValidToken();
      if (!validToken) {
        navigate('/account');
        return;
      }

      try {
        const decoded = jwtDecode<JwtPayload>(validToken);
        let name = decoded.FullName || decoded.unique_name || 'Người dùng';
        let email = decoded.email || 'Chưa cập nhật email';
        let avatar = decoded.AvatarUrl || '/icon/avata_boy_1.avif';

        setUserInfo({ name, email, avatar });
      } catch (err) {
        localStorage.removeItem('token');
        localStorage.removeItem('refreshToken');
        window.dispatchEvent(new Event('auth-changed'));
        navigate('/account');
      }
    };

    verifyAndLoadUser();
  }, [navigate]);

  return (
    <MainLayout>
      <div className="me-page">
        <div className="me-header-bg"></div>
        
        <div className="me-content">
          <Link to="/UserProfile" className="me-profile-card" style={{ textDecoration: 'none' }}>
            <div className="me-avatar-container">
              <img src={userInfo.avatar || undefined} alt="Avatar" className="me-avatar" />
            </div>
            <div className="me-info">
              <h2 className="me-name">{userInfo.name}</h2>
              <p className="me-email">{userInfo.email}</p>
            </div>
            <ChevronRight color="white" />
          </Link>

          <div className="me-dashboard-box">
            <Link to="/member" className="me-membership" style={{ textDecoration: 'none', cursor: 'pointer' }}>
              <span className="me-membership-icon">💎</span>
              <span className="me-membership-text">Hạng thành viên</span>
              <ChevronRight color="white" size={16} style={{ marginLeft: '4px' }} />
            </Link>

            {/* Quick Actions Grid */}
            <div className="me-grid-actions">
              <Link to="/reservedBooking" className="me-action-item" style={{ textDecoration: 'none', color: 'inherit' }}>
                <div className="me-action-icon">
                  <span style={{ fontSize: '28px' }}>📅</span>
                </div>
                <span>Lịch đã đặt</span>
              </Link>
              <Link to="/notifications" className="me-action-item" style={{ textDecoration: 'none', color: 'inherit' }}>
                <div className="me-action-icon">
                  <span style={{ fontSize: '28px' }}>🎉</span>
                </div>
                <span>Thông báo</span>
              </Link>
              <div
                className="me-action-item"
                style={{ cursor: 'pointer' }}
                onClick={() => toast.info('Tính năng Khoá học đang được phát triển.')}
              >
                <div className="me-action-icon">
                  <span style={{ fontSize: '28px' }}>📚</span>
                </div>
                <span>Khoá học</span>
              </div>
              <div
                className="me-action-item"
                style={{ cursor: 'pointer' }}
                onClick={() => toast.info('Tính năng Ưu đãi đang được phát triển.')}
              >
                <div className="me-action-icon">
                  <span style={{ fontSize: '28px' }}>🎁</span>
                </div>
                <span>Ưu đãi</span>
              </div>
            </div>
          </div>

          <div className="me-card-container">

            <div className="me-menu-section">
              <h3 className="me-menu-title">Hoạt động</h3>
              <div className="me-menu-list">
                <Link to="/teams" className="me-menu-item">
                  <Users className="me-menu-icon" />
                  <span className="me-menu-text">Nhóm của tôi</span>
                  <ChevronRight className="me-menu-chevron" size={20} />
                </Link>
                <div
                  className="me-menu-item"
                  style={{ cursor: 'pointer' }}
                  onClick={() => toast.info('Tính năng Danh sách lịch học đang được phát triển.')}
                >
                  <GraduationCap className="me-menu-icon" />
                  <span className="me-menu-text">Danh sách lịch học</span>
                  <ChevronRight className="me-menu-chevron" size={20} />
                </div>
                <div
                  className="me-menu-item"
                  style={{ cursor: 'pointer' }}
                  onClick={() => toast.info('Tính năng Gói hội viên đang được phát triển.')}
                >
                  <Crown className="me-menu-icon" />
                  <span className="me-menu-text">Gói hội viên</span>
                  <ChevronRight className="me-menu-chevron" size={20} />
                </div>
              </div>
            </div>

            <div className="me-menu-section">
              <h3 className="me-menu-title">Hệ thống</h3>
              <div className="me-menu-list">
                <Link to="/settings" className="me-menu-item">
                  <Settings className="me-menu-icon" />
                  <span className="me-menu-text">Cài đặt</span>
                  <ChevronRight className="me-menu-chevron" size={20} />
                </Link>
                <div
                  className="me-menu-item"
                  style={{ cursor: 'pointer' }}
                  onClick={() => toast.info('SportConnect phiên bản 1.1.0')}
                >
                  <Info className="me-menu-icon" />
                  <span className="me-menu-text">Thông tin phiên bản</span>
                  <ChevronRight className="me-menu-chevron" size={20} />
                </div>
                <div
                  className="me-menu-item"
                  style={{ cursor: 'pointer' }}
                  onClick={() => toast.info('Điều khoản và chính sách đang được cập nhật.')}
                >
                  <ShieldCheck className="me-menu-icon" />
                  <span className="me-menu-text">Điều khoản và chính sách</span>
                  <ChevronRight className="me-menu-chevron" size={20} />
                </div>
                <div
                  className="me-menu-item"
                  style={{ cursor: 'pointer' }}
                  onClick={() => toast.info('SportConnect 1.1.0 — Ghép kèo, đặt sân & quản lý đội nhóm.')}
                >
                  <Sparkles className="me-menu-icon" />
                  <span className="me-menu-text">Ứng dụng có gì mới</span>
                  <ChevronRight className="me-menu-chevron" size={20} />
                </div>
              </div>
            </div>

            <div className="me-footer">
              <p>Thông tin phiên bản: 1.1.0</p>
            </div>
          </div>
        </div>
      </div>
    </MainLayout>
  );
}
