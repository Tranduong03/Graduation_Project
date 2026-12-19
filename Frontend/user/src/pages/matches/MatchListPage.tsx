import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAllMatches } from '../../hooks/queries/useMatchQueries';
import { useSportCategories } from '../../hooks/queries/usePublicQueries';
import { useJoinMatch, useCancelMatch } from '../../hooks/mutations/useMatchMutations';
import { ShieldAlert, Brain, Settings } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import axiosClient from '../../api/axiosClient';
import MatchCard2 from '../../components/matches/MatchCard2';
import { getCurrentUserId } from '../../utils/auth';
import { TabUnderline } from '../../components/ui/AnimatedTabs';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage, type ApiResponse, type MatchDto } from '../../types';
import './matches.css';

export default function MatchListPage() {
  const navigate = useNavigate();
  const { toast } = useToast();
  const [statusFilter, setStatusFilter] = useState<string>('MY_HOST_OPEN');
  const [searchTerm, setSearchTerm] = useState<string>('');
  
  // AI Recommendation states
  const [, setRecommendations] = useState<MatchDto[]>([]);
  const [showQuickMatchModal, setShowQuickMatchModal] = useState(false);
  const [quickSport, setQuickSport] = useState('Cầu lông');
  const [quickLevel, setQuickLevel] = useState('Trung bình');
  const [quickLocation, setQuickLocation] = useState('Quận 7');
  const [quickMatching, setQuickMatching] = useState(false);

  const token = localStorage.getItem('token');

  useEffect(() => {
    if (token) {
      axiosClient
        .get('/users/recommendations/matches')
        .then((raw) => {
          const res = raw as unknown as ApiResponse<MatchDto[]>;
          if (res.isSuccess) {
            setRecommendations(res.data ?? []);
          }
        })
        .catch((err) => console.error('Error loading recommendations:', err));
    }
  }, [token]);

  const handleQuickMatchSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!token) {
      toast.warning('Vui lòng đăng nhập để sử dụng tính năng tìm nhanh kèo!');
      navigate('/login');
      return;
    }

    setQuickMatching(true);
    try {
      const res = (await axiosClient.post('/users/quick-match', {
        sportType: quickSport,
        skillLevel: quickLevel,
        preferredLocation: quickLocation,
      })) as unknown as ApiResponse<MatchDto | null>;

      if (res.isSuccess && res.data) {
        toast.success('Đã tìm thấy kèo đấu hoàn hảo! Đang chuyển hướng bạn...');
        setShowQuickMatchModal(false);
        navigate(`/matches/${res.data.id}`);
      } else {
        toast.info(
          res.message ||
            'Không tìm thấy kèo đấu nào phù hợp với yêu cầu hiện tại. Bạn có thể tự tạo kèo đấu mới hoặc xem các gợi ý khác!',
        );
      }
    } catch (err: unknown) {
      toast.error('Lỗi ghép đối nhanh: ' + getApiErrorMessage(err));
    } finally {
      setQuickMatching(false);
    }
  };
  
  const currentUserId = getCurrentUserId();
  const cancelMutation = useCancelMatch();

  const getQueryStatus = (status: string) => {
    if (status === 'MY_HOST_OPEN') return 'OPEN';
    if (status === 'CANCELLED') return 'CANCELLED';
    if (status === 'FULL') return 'FULL';
    return ''; // ALL
  };

  const { data: matchesData = [], isLoading } = useAllMatches(getQueryStatus(statusFilter));
  const { data: sportsData = [] } = useSportCategories();
  const joinMutation = useJoinMatch();

  console.log('MatchListPage Debug:', {
    currentUserId,
    matchesCount: matchesData.length,
    matches: matchesData.map((m) => ({ id: m.id, title: m.title, hostId: m.hostId, status: m.status })),
    statusFilter
  });

  const handleCancel = async (matchId: string) => {
    if (!window.confirm('Cảnh báo: Bạn có chắc chắn muốn HỦY kèo đấu này không?')) return;
    try {
      await cancelMutation.mutateAsync(matchId);
      toast.success('Đã hủy kèo đấu thành công!');
    } catch (error: unknown) {
      toast.error('Lỗi khi hủy kèo: ' + getApiErrorMessage(error));
    }
  };

  const filteredMatches = matchesData.filter((match) => {
    // Search Term Filter
    if (searchTerm) {
      const lowerSearch = searchTerm.toLowerCase();
      const matchSearch = (
        match.title.toLowerCase().includes(lowerSearch) ||
        match.venueName.toLowerCase().includes(lowerSearch) ||
        match.courtName.toLowerCase().includes(lowerSearch)
      );
      if (!matchSearch) return false;
    }

    // Only show matches created by the current user
    const isMyMatch = match.hostId && currentUserId && match.hostId.toLowerCase() === currentUserId.toLowerCase();
    if (!isMyMatch) {
      return false;
    }

    return true;
  });

  const handleJoin = async (matchId: string) => {
    const token = localStorage.getItem('token');
    if (!token) {
      toast.warning('Vui lòng đăng nhập để tham gia kèo!');
      navigate('/login');
      return;
    }

    try {
      await joinMutation.mutateAsync(matchId);
      toast.success('Đã gửi yêu cầu tham gia thành công. Vui lòng chờ host phê duyệt!');
    } catch (error: unknown) {
      toast.error('Lỗi khi tham gia kèo: ' + getApiErrorMessage(error));
    }
  };

  if (!token) {
    return (
      <MainLayout>
        <div className="settings-header" style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', width: '100%' }}>
          <h1 className="settings-title">Quản lý kèo đấu</h1>
        </div>
        <div className="match-list-container" style={{ paddingTop: '20px' }}>
          <div className="match-list-empty" style={{ padding: '40px 20px', textAlign: 'center' }}>
            <ShieldAlert size={48} className="match-list-empty-icon" style={{ margin: '0 auto 16px auto', color: '#64748b' }} />
            <h3 className="match-list-empty-title" style={{ fontSize: '18px', fontWeight: '700', marginBottom: '8px' }}>
              Yêu cầu đăng nhập
            </h3>
            <p style={{ margin: '0 0 20px 0', color: '#64748b', fontSize: '14px' }}>
              Vui lòng đăng nhập để xem và quản lý kèo đấu của bạn.
            </p>
            <button
              onClick={() => navigate('/login')}
              style={{
                padding: '10px 24px',
                backgroundColor: '#047857',
                color: 'white',
                border: 'none',
                borderRadius: '12px',
                fontWeight: '600',
                fontSize: '14px',
                cursor: 'pointer',
                transition: 'background-color 0.2s'
              }}
            >
              Đăng nhập ngay
            </button>
          </div>
        </div>
      </MainLayout>
    );
  }

  return (
    <MainLayout>
      <div className="settings-header" style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', width: '100%' }}>
        <h1 className="settings-title">Quản lý kèo đấu</h1>
      </div>

      <div className="match-list-container" style={{ paddingTop: '20px' }}>
        <p className="match-list-subtitle" style={{ marginBottom: 16 }}>
          Theo dõi và quản lý các kèo đấu bạn đã tham gia hoặc do bạn tự tổ chức làm host.
        </p>
        
        <div className="match-list-controls" style={{ display: 'flex', gap: 12, marginBottom: 20, width: '100%' }}>
          {token && (
            <button
              onClick={() => setShowQuickMatchModal(true)}
              className="match-list-quick-btn"
              style={{ flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 8, height: '46px', margin: 0 }}
            >
              <Brain size={16} />
              Ghép đối nhanh
            </button>
          )}
          <button
            onClick={() => toast.info('Tính năng sắp được hỗ trợ!')}
            className="match-list-settings-btn"
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              gap: 6,
              padding: '0 20px',
              backgroundColor: '#ffffff',
              color: '#334155',
              border: '1px solid #cbd5e1',
              borderRadius: '12px',
              fontSize: '14px',
              fontWeight: '600',
              cursor: 'pointer',
              height: '46px',
              transition: 'all 0.2s'
            }}
          >
            <Settings size={16} />
            Thiết lập
          </button>
        </div>

        {/* Search Bar */}
        <div className="match-list-search-wrapper" style={{ marginBottom: 20 }}>
          <input 
            type="text" 
            placeholder="Tìm tên kèo, tên sân..." 
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="match-list-search-input"
            style={{ width: '100%', boxSizing: 'border-box' }}
          />
          <svg width="18" height="18" fill="none" viewBox="0 0 24 24" stroke="#94a3b8" className="match-list-search-icon">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </div>

        {/* Animated Tab Bar */}
        <div className="owner-venue-tabs-bar" style={{ display: 'flex', borderBottom: '1px solid #cbd5e1', marginBottom: 20, position: 'relative' }}>
          {[
            { id: 'MY_HOST_OPEN', label: 'Đang tuyển' },
            { id: 'CANCELLED', label: 'Đã hủy' },
            { id: 'FULL', label: 'Đã đủ' },
            { id: 'ALL', label: 'Tất cả' }
          ].map(tab => (
            <button
              key={tab.id}
              onClick={() => setStatusFilter(tab.id)}
              className={`owner-venue-tab ${statusFilter === tab.id ? 'active' : ''}`}
              style={{
                flex: 1,
                padding: '12px 6px',
                border: 'none',
                background: 'none',
                fontSize: '14px',
                fontWeight: 600,
                color: statusFilter === tab.id ? '#047857' : '#64748b',
                cursor: 'pointer',
                position: 'relative',
                textAlign: 'center'
              }}
            >
              {tab.label}
              {statusFilter === tab.id && (
                <TabUnderline 
                  layoutId="matchListTabUnderline" 
                  color="#047857" 
                  height="3px" 
                  left={0} 
                  right={0} 
                />
              )}
            </button>
          ))}
        </div>

        {/* Matches Grid */}
        {isLoading ? (
          <div className="match-list-loading">Đang tải danh sách kèo đấu...</div>
        ) : filteredMatches.length === 0 ? (
          <div className="match-list-empty">
            <ShieldAlert size={48} className="match-list-empty-icon" />
            <h3 className="match-list-empty-title">
              Không tìm thấy kèo đấu nào
            </h3>
            <p style={{ margin: 0 }}>Hãy thử thay đổi bộ lọc hoặc quay lại sau.</p>
          </div>
        ) : (
          <div className="match-list-grid">
            {filteredMatches.map((match) => {
              const isMyHost = match.hostId && currentUserId && match.hostId.toLowerCase() === currentUserId.toLowerCase();
              return (
                <MatchCard2
                  key={match.id}
                  match={match}
                  onJoin={handleJoin}
                  onClick={() => navigate(`/matches/${match.id}`)}
                >
                  {/* Host specific actions for management in "Đang tuyển" */}
                  {statusFilter === 'MY_HOST_OPEN' && isMyHost && match.status === 'OPEN' && (
                    <div style={{ display: 'flex', gap: 10, borderTop: '1px solid #f1f5f9', paddingTop: 12, marginTop: 12 }}>
                      <button
                        onClick={(e) => {
                          e.stopPropagation();
                          navigate(`/matches/${match.id}`);
                        }}
                        style={{
                          flex: 1,
                          padding: '8px 12px',
                          borderRadius: 8,
                          border: '1px solid #047857',
                          color: '#047857',
                          backgroundColor: 'transparent',
                          fontWeight: 600,
                          fontSize: 13,
                          cursor: 'pointer',
                          display: 'flex',
                          alignItems: 'center',
                          justifyContent: 'center'
                        }}
                      >
                        Chỉnh sửa
                      </button>
                      <button
                        onClick={(e) => {
                          e.stopPropagation();
                          handleCancel(match.id);
                        }}
                        style={{
                          flex: 1,
                          padding: '8px 12px',
                          borderRadius: 8,
                          border: 'none',
                          color: 'white',
                          backgroundColor: '#dc2626',
                          fontWeight: 600,
                          fontSize: 13,
                          cursor: 'pointer',
                          display: 'flex',
                          alignItems: 'center',
                          justifyContent: 'center'
                        }}
                      >
                        Hủy kèo
                      </button>
                    </div>
                  )}
                </MatchCard2>
              );
            })}
          </div>
        )}

        {/* Modal: Quick Match */}
        {showQuickMatchModal && (
          <div className="quick-match-overlay">
            <div className="quick-match-modal">
              <div className="quick-match-modal-header">
                <Brain size={24} color="#10b981" />
                <h2 className="quick-match-modal-title">Ghép đối nhanh AI</h2>
              </div>
              <p className="quick-match-modal-desc">
                Hệ thống AI sẽ quét toàn bộ các kèo đấu đang hoạt động và ghép nối bạn vào trận đấu phù hợp nhất với trình độ và khu vực của bạn.
              </p>

              <form onSubmit={handleQuickMatchSubmit}>
                <div className="quick-match-form-group">
                  <label className="quick-match-label">Môn thể thao</label>
                  <select
                    value={quickSport}
                    onChange={(e) => setQuickSport(e.target.value)}
                    className="quick-match-select"
                  >
                    {sportsData.map((cat) => (
                      <option key={cat.id || cat.name} value={cat.name}>{cat.name}</option>
                    ))}
                  </select>
                </div>

                <div className="quick-match-form-group">
                  <label className="quick-match-label">Trình độ mong muốn</label>
                  <select
                    value={quickLevel}
                    onChange={(e) => setQuickLevel(e.target.value)}
                    className="quick-match-select"
                  >
                    <option value="Mới chơi">Mới chơi</option>
                    <option value="Trung bình">Trung bình</option>
                    <option value="Nâng cao">Nâng cao</option>
                  </select>
                </div>

                <div className="quick-match-form-group last">
                  <label className="quick-match-label">Khu vực hoạt động</label>
                  <input
                    type="text"
                    required
                    placeholder="VD: Quận 7"
                    value={quickLocation}
                    onChange={(e) => setQuickLocation(e.target.value)}
                    className="quick-match-input"
                  />
                </div>

                <div className="quick-match-actions">
                  <button
                    type="button"
                    onClick={() => setShowQuickMatchModal(false)}
                    className="quick-match-cancel-btn"
                  >
                    Hủy
                  </button>
                  <button
                    type="submit"
                    disabled={quickMatching}
                    className="quick-match-submit-btn"
                  >
                    {quickMatching ? 'Đang ghép...' : 'Bắt đầu ghép'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        )}

      </div>
    </MainLayout>
  );
}
