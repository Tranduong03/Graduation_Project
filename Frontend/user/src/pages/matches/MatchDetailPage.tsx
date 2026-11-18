import { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useMatchDetail } from '../../hooks/queries/useMatchQueries';
import { useJoinMatch, useApproveJoinRequest, useRejectJoinRequest, useLeaveMatch, useCancelMatch, useUpdateAttendance, useAddExternalPlayer } from '../../hooks/mutations/useMatchMutations';
import { ChevronLeft, User, Users, MapPin, Calendar, CircleDollarSign, Check, Info } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import { getCurrentUserId } from '../../utils/auth';
import { formatMatchTime } from '../../utils/time';
import { getDisplayCourtName } from '../../utils/match';
import { useToast } from '../../context/ToastContext';
import './matches.css';

export default function MatchDetailPage() {
  const { id: matchId } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { toast } = useToast();

  const { data: match, isLoading } = useMatchDetail(matchId!);
  const joinMutation = useJoinMatch();
  const approveMutation = useApproveJoinRequest();
  const rejectMutation = useRejectJoinRequest();
  const leaveMutation = useLeaveMatch();
  const cancelMutation = useCancelMatch();
  const attendanceMutation = useUpdateAttendance();
  const addExternalMutation = useAddExternalPlayer();

  const [externalName, setExternalName] = useState('');

  const handleAddExternal = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!externalName.trim()) return;
    try {
      await addExternalMutation.mutateAsync({ matchId: matchId!, playerName: externalName.trim() });
      setExternalName('');
      toast.success('Thêm người chơi ngoài thành công!');
    } catch (error: any) {
      toast.error('Lỗi: ' + (error.response?.data?.message || error.message));
    }
  };

  // Get current logged-in user id
  const token = localStorage.getItem('token');
  const currentUserId = getCurrentUserId();

  const handleJoin = async () => {
    if (!token) {
      toast.warning('Vui lòng đăng nhập để tham gia kèo!');
      navigate('/login');
      return;
    }

    try {
      await joinMutation.mutateAsync(matchId!);
      toast.success('Gửi yêu cầu tham gia thành công!');
    } catch (error: any) {
      toast.error('Lỗi: ' + (error.response?.data?.message || error.message));
    }
  };

  const handleApprove = async (userId: string) => {
    try {
      await approveMutation.mutateAsync({ matchId: matchId!, userId });
      toast.success('Đã duyệt người chơi tham gia trận đấu!');
    } catch (error: any) {
      toast.error('Lỗi khi duyệt: ' + (error.response?.data?.message || error.message));
    }
  };

  const handleReject = async (userId: string) => {
    if (!window.confirm('Bạn có chắc chắn muốn từ chối yêu cầu tham gia này không?')) return;
    try {
      await rejectMutation.mutateAsync({ matchId: matchId!, userId });
      toast.success('Đã từ chối yêu cầu gia nhập!');
    } catch (error: any) {
      toast.error('Lỗi khi từ chối: ' + (error.response?.data?.message || error.message));
    }
  };

  const handleLeave = async () => {
    if (!window.confirm('Bạn có chắc chắn muốn rời kèo đấu này không?')) return;
    try {
      await leaveMutation.mutateAsync(matchId!);
      toast.success('Bạn đã rời kèo đấu thành công!');
    } catch (error: any) {
      toast.error('Lỗi khi rời kèo: ' + (error.response?.data?.message || error.message));
    }
  };

  const handleCancel = async () => {
    if (!window.confirm('Cảnh báo: Bạn có chắc chắn muốn HỦY kèo đấu này không?')) return;
    try {
      await cancelMutation.mutateAsync(matchId!);
      toast.success('Đã hủy kèo đấu thành công!');
      navigate('/matches');
    } catch (error: any) {
      toast.error('Lỗi khi hủy kèo: ' + (error.response?.data?.message || error.message));
    }
  };

  const handleAttendance = async (userId: string, status: string) => {
    try {
      await attendanceMutation.mutateAsync({ matchId: matchId!, userId, status });
      toast.success('Cập nhật trạng thái điểm danh thành công!');
    } catch (error: any) {
      toast.error('Lỗi khi điểm danh: ' + (error.response?.data?.message || error.message));
    }
  };

  if (isLoading) return <MainLayout><div style={{ padding: 40, textAlign: 'center' }}>Đang tải thông tin kèo đấu...</div></MainLayout>;
  if (!match) return <MainLayout><div style={{ padding: 40, textAlign: 'center' }}>Không tìm thấy thông tin kèo đấu.</div></MainLayout>;

  const isHost = currentUserId === match.hostId;
  const isPlayer = match.players.some(p => p.userId === currentUserId && (p.status === 'APPROVED' || p.status === 'ATTENDED' || p.status === 'NO_SHOW'));
  const hasRequested = match.players.some(p => p.userId === currentUserId && p.status === 'PENDING');

  const approvedPlayers = match.players.filter(p => p.status === 'APPROVED' || p.status === 'ATTENDED' || p.status === 'NO_SHOW');
  const pendingRequests = match.players.filter(p => p.status === 'PENDING');

  const { dateStr, timeStr } = formatMatchTime(match.startTime, match.endTime, true, true);

  return (
    <MainLayout>
      <div className="match-detail-container">
        <button 
          className="icon-btn" 
          onClick={() => navigate('/matches')} 
          style={{ 
            display: 'flex', 
            alignItems: 'center', 
            gap: 8, 
            marginBottom: 24, 
            border: 'none', 
            background: 'none', 
            cursor: 'pointer',
            fontSize: '15px',
            color: '#64748b',
            fontWeight: '600'
          }}
        >
          <ChevronLeft size={20} /> Danh sách kèo
        </button>

        <div className="match-detail-grid">
          
          {/* Match Specs Column */}
          <div>
            <div className="match-detail-spec-card">
              <div className="match-detail-spec-header">
                <span className={`match-detail-status ${match.status.toLowerCase()}`}>
                  {match.status === 'OPEN' ? 'ĐANG TUYỂN' : match.status === 'CANCELLED' ? 'ĐÃ HỦY' : 'ĐÃ ĐỦ'}
                </span>
                <span className="match-detail-level">
                  Trình độ: <strong>{match.skillLevel}</strong>
                </span>
              </div>

              <h1 className="match-detail-title">
                {match.title}
              </h1>

              {/* Specs List */}
              <div className="match-detail-specs-list">
                <div className="match-detail-spec-item">
                  <MapPin size={20} className="match-detail-spec-icon" />
                  <div>
                    <div className="match-detail-spec-label">Địa điểm sân</div>
                    <div className="match-detail-spec-value">
                      {match.venueName} - {getDisplayCourtName(match)}
                    </div>
                  </div>
                </div>

                <div className="match-detail-spec-item">
                  <Calendar size={20} className="match-detail-spec-icon" />
                  <div>
                    <div className="match-detail-spec-label">Thời gian</div>
                    <div className="match-detail-spec-value">
                      {dateStr} <span className="match-detail-spec-value-sub">({timeStr})</span>
                    </div>
                  </div>
                </div>

                <div className="match-detail-spec-item">
                  <CircleDollarSign size={20} className="match-detail-spec-icon" />
                  <div>
                    <div className="match-detail-spec-label">Phí tham gia dự kiến</div>
                    <div className="match-detail-spec-value">
                      {match.feePerPlayer === 0 ? 'Miễn phí' : `${match.feePerPlayer.toLocaleString('vi-VN')}đ / người`}
                    </div>
                  </div>
                </div>

                <div className="match-detail-spec-item">
                  <User size={20} className="match-detail-spec-icon" />
                  <div>
                    <div className="match-detail-spec-label">Chủ kèo (Host)</div>
                    <div className="match-detail-spec-value">
                      {match.hostName} {isHost && <span style={{ fontSize: '12px', color: '#3b82f6', fontWeight: 'normal' }}>(Bạn)</span>}
                    </div>
                  </div>
                </div>
              </div>

              {/* Action Buttons */}
              {isHost ? (
                <div>
                  {match.status !== 'CANCELLED' ? (
                    <button
                      onClick={handleCancel}
                      className="match-detail-cancel-btn"
                    >
                      Hủy kèo đấu
                    </button>
                  ) : (
                    <div className="match-detail-cancelled-banner">
                      Kèo đấu đã bị hủy
                    </div>
                  )}
                </div>
              ) : (
                <div>
                  {match.status === 'CANCELLED' ? (
                    <div className="match-detail-cancelled-banner">
                      Kèo đấu này đã bị hủy bởi Host
                    </div>
                  ) : isPlayer ? (
                    <div style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
                      <div className="match-detail-joined-banner">
                        <Check size={18} /> Bạn đã tham gia kèo đấu này
                      </div>
                      <button
                        onClick={handleLeave}
                        className="match-detail-leave-btn"
                      >
                        Rời kèo đấu
                      </button>
                    </div>
                  ) : hasRequested ? (
                    <div className="match-detail-requested-banner">
                      <Info size={18} /> Đã gửi yêu cầu (Chờ host duyệt)
                    </div>
                  ) : match.status === 'OPEN' ? (
                    <button
                      onClick={handleJoin}
                      className="match-detail-join-btn"
                    >
                      Gửi yêu cầu tham gia kèo
                    </button>
                  ) : (
                    <button
                      disabled
                      className="match-detail-full-btn"
                    >
                      Kèo đấu đã đầy
                    </button>
                  )}
                </div>
              )}
            </div>
          </div>

          {/* Members & Requests Column */}
          <div className="match-detail-sidebar">
            
            {/* Approved Members Card */}
            <div className="match-detail-card">
              <h2 className="match-detail-card-title">
                <Users size={20} />
                Thành viên đã tham gia ({approvedPlayers.length + 1}/{match.maxPlayers})
              </h2>

              <div className="match-detail-players-list">
                {/* Host Item */}
                <div className="match-detail-player-item">
                  <div className="match-detail-player-left">
                    <div className="match-detail-player-avatar host">
                      H
                    </div>
                    <span className="match-detail-player-name">{match.hostName}</span>
                  </div>
                  <span className="match-detail-host-tag">
                    HOST
                  </span>
                </div>

                {/* Other Approved Players */}
                {approvedPlayers.map((player) => (
                  <div key={player.userId} className="match-detail-player-item">
                    <div className="match-detail-player-left">
                      <div className={`match-detail-player-avatar ${player.isGuest ? 'guest' : 'user'}`}>
                        {player.userName[0]?.toUpperCase() || 'U'}
                      </div>
                      <span className="match-detail-player-name">
                        {player.userName}
                        {player.isGuest && (
                          <span className="match-detail-guest-tag">
                            Ngoài
                          </span>
                        )}
                      </span>
                    </div>
                    
                    <div className="match-detail-player-right">
                      {/* Status Badge */}
                      {player.status === 'APPROVED' && (
                        <span className="match-detail-player-status approved">
                          Đã duyệt
                        </span>
                      )}
                      {player.status === 'ATTENDED' && (
                        <span className="match-detail-player-status attended">
                          Đã đến
                        </span>
                      )}
                      {player.status === 'NO_SHOW' && (
                        <span className="match-detail-player-status noshow">
                          Vắng mặt
                        </span>
                      )}

                      {/* Host Attendance Toggles */}
                      {isHost && (
                        <div className="match-detail-attendance-controls">
                          <button
                            onClick={() => handleAttendance(player.userId, player.status === 'ATTENDED' ? 'APPROVED' : 'ATTENDED')}
                            className={`match-detail-attendance-btn attended ${player.status === 'ATTENDED' ? 'active' : ''}`}
                            title="Đánh dấu đã đến"
                          >
                            Đã đến
                          </button>
                          <button
                            onClick={() => handleAttendance(player.userId, player.status === 'NO_SHOW' ? 'APPROVED' : 'NO_SHOW')}
                            className={`match-detail-attendance-btn noshow ${player.status === 'NO_SHOW' ? 'active' : ''}`}
                            title="Đánh dấu vắng mặt"
                          >
                            Vắng
                          </button>
                        </div>
                      )}
                    </div>
                  </div>
                ))}
              </div>

              {/* Add External Player (Host view only) */}
              {isHost && match.status !== 'CANCELLED' && (
                <div className="match-detail-ext-section">
                  <div className="match-detail-ext-title">
                    Thêm thành viên đăng ký bên ngoài (không dùng App):
                  </div>
                  <form onSubmit={handleAddExternal} className="match-detail-ext-form">
                    <input
                      type="text"
                      placeholder="Nhập tên người chơi..."
                      value={externalName}
                      onChange={(e) => setExternalName(e.target.value)}
                      className="match-detail-ext-input"
                      required
                    />
                    <button
                      type="submit"
                      className="match-detail-ext-submit"
                    >
                      Thêm
                    </button>
                  </form>
                </div>
              )}
            </div>

            {/* Pending Requests Card (Host view only) */}
            {isHost && (
              <div className="match-detail-card">
                <h2 className="match-detail-card-title">
                  Yêu cầu đang chờ duyệt ({pendingRequests.length})
                </h2>

                {pendingRequests.length === 0 ? (
                  <p style={{ fontSize: '14px', color: '#64748b', margin: 0, textAlign: 'center', padding: '20px 0' }}>
                    Không có yêu cầu nào đang chờ.
                  </p>
                ) : (
                  <div className="match-detail-players-list">
                    {pendingRequests.map((request) => (
                      <div 
                        key={request.userId} 
                        className="match-detail-req-item"
                      >
                        <div className="match-detail-player-left">
                          <span className="match-detail-player-name">{request.userName}</span>
                        </div>
                        <div className="match-detail-req-actions">
                          <button
                            onClick={() => handleApprove(request.userId)}
                            className="match-detail-req-btn approve"
                          >
                            Duyệt
                          </button>
                          <button
                            onClick={() => handleReject(request.userId)}
                            className="match-detail-req-btn reject"
                          >
                            Từ chối
                          </button>
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}

          </div>

        </div>
      </div>
    </MainLayout>
  );
}
