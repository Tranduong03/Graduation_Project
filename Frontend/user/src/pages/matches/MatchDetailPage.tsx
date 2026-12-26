import { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useMatchDetail } from '../../hooks/queries/useMatchQueries';
import { useJoinMatch, useApproveJoinRequest, useRejectJoinRequest, useLeaveMatch, useCancelMatch, useCompleteMatch, useUpdateAttendance, useAddExternalPlayer } from '../../hooks/mutations/useMatchMutations';
import { ChevronLeft, User, Users, MapPin, Calendar, CircleDollarSign, Check, Info, ShieldCheck, AlertTriangle } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import { getCurrentUserId } from '../../utils/auth';
import { formatMatchTime } from '../../utils/time';
import { getDisplayCourtName } from '../../utils/match';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage } from '../../types';
import './matches.css';
import detailStyles from './MatchDetailPage.module.css';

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
  const completeMutation = useCompleteMatch();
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
    } catch (error: unknown) {
      toast.error('Lỗi: ' + getApiErrorMessage(error));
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
    } catch (error: unknown) {
      toast.error('Lỗi: ' + getApiErrorMessage(error));
    }
  };

  const handleApprove = async (userId: string) => {
    try {
      await approveMutation.mutateAsync({ matchId: matchId!, userId });
      toast.success('Đã duyệt người chơi tham gia trận đấu!');
    } catch (error: unknown) {
      toast.error('Lỗi khi duyệt: ' + getApiErrorMessage(error));
    }
  };

  const handleReject = async (userId: string) => {
    if (!window.confirm('Bạn có chắc chắn muốn từ chối yêu cầu tham gia này không?')) return;
    try {
      await rejectMutation.mutateAsync({ matchId: matchId!, userId });
      toast.success('Đã từ chối yêu cầu gia nhập!');
    } catch (error: unknown) {
      toast.error('Lỗi khi từ chối: ' + getApiErrorMessage(error));
    }
  };

  const handleLeave = async () => {
    if (!window.confirm('Bạn có chắc chắn muốn rời kèo đấu này không?')) return;
    try {
      await leaveMutation.mutateAsync(matchId!);
      toast.success('Bạn đã rời kèo đấu thành công!');
    } catch (error: unknown) {
      toast.error('Lỗi khi rời kèo: ' + getApiErrorMessage(error));
    }
  };

  const handleCancel = async () => {
    if (!window.confirm('Cảnh báo: Bạn có chắc chắn muốn HỦY kèo đấu này không?')) return;
    try {
      await cancelMutation.mutateAsync(matchId!);
      toast.success('Đã hủy kèo đấu thành công!');
      navigate('/matches');
    } catch (error: unknown) {
      toast.error('Lỗi khi hủy kèo: ' + getApiErrorMessage(error));
    }
  };

  const handleComplete = async () => {
    if (
      !window.confirm(
        'Hoàn tất kèo đấu sẽ khóa trạng thái điểm danh và tự động cập nhật điểm uy tín (TrustScore) cùng số kèo hoàn thành cho các thành viên. Bạn chắc chắn muốn chốt?',
      )
    ) {
      return;
    }
    try {
      await completeMutation.mutateAsync(matchId!);
      toast.success('Đã hoàn tất kèo đấu và cập nhật điểm uy tín thành viên!');
    } catch (error: unknown) {
      toast.error('Lỗi khi hoàn tất kèo: ' + getApiErrorMessage(error));
    }
  };

  const handleAttendance = async (userId: string, status: string) => {
    try {
      await attendanceMutation.mutateAsync({ matchId: matchId!, userId, status });
      toast.success('Cập nhật trạng thái điểm danh thành công!');
    } catch (error: unknown) {
      toast.error('Lỗi khi điểm danh: ' + getApiErrorMessage(error));
    }
  };

  if (isLoading) return <MainLayout><div style={{ padding: 40, textAlign: 'center' }}>Đang tải thông tin kèo đấu...</div></MainLayout>;
  if (!match) return <MainLayout><div style={{ padding: 40, textAlign: 'center' }}>Không tìm thấy thông tin kèo đấu.</div></MainLayout>;

  const isHost = currentUserId === match.hostId;
  const isCountHiddenForViewer = Boolean(match.isPlayerCountHidden) && !isHost;
  const isPlayer = match.players.some(p => p.userId === currentUserId && (p.status === 'APPROVED' || p.status === 'ATTENDED' || p.status === 'NO_SHOW'));
  const hasRequested = match.players.some(p => p.userId === currentUserId && p.status === 'PENDING');

  const approvedPlayers = match.players.filter(p => p.status === 'APPROVED' || p.status === 'ATTENDED' || p.status === 'NO_SHOW');
  const pendingRequests = match.players.filter(p => p.status === 'PENDING');
  const isClosedMatch = match.status === 'CANCELLED' || match.status === 'COMPLETED';
  const approvalModeLabel =
    match.approvalMode === 'AUTO_ALL'
      ? 'Tự duyệt tất cả'
      : match.approvalMode === 'AUTO_CRITERIA'
        ? 'Tự duyệt theo tiêu chí'
        : 'Host duyệt tay';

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
                  {match.status === 'OPEN'
                    ? 'ĐANG TUYỂN'
                    : match.status === 'CANCELLED'
                      ? 'ĐÃ HỦY'
                      : match.status === 'COMPLETED'
                        ? 'ĐÃ HOÀN TẤT'
                        : 'ĐÃ ĐỦ'}
                </span>
                <span className="match-detail-level">
                  Trình độ: <strong>{match.skillLevel}</strong>
                </span>
              </div>

              <div className={detailStyles.badgesRow}>
                {match.isVerifiedVenueBooking || (match.bookingId && match.bookingStatus === 'CONFIRMED') ? (
                  <span className={detailStyles.badgeVerified}>
                    <ShieldCheck size={14} /> Sân đã xác nhận
                  </span>
                ) : match.bookingId && match.bookingStatus === 'PENDING' ? (
                  <span className={detailStyles.badgePendingVenue}>Chờ sân duyệt bill</span>
                ) : (
                  <span className={detailStyles.badgeExternal}>Sân ngoài hệ thống</span>
                )}
                <span className={detailStyles.badgeApproval}>{approvalModeLabel}</span>
              </div>

              {match.detachedFromBookingReason && (
                <div className={detailStyles.detachedBanner}>
                  <AlertTriangle size={15} style={{ verticalAlign: 'text-bottom', marginRight: 6 }} />
                  <strong>Lịch sân liên kết đã bị hủy:</strong> {match.detachedFromBookingReason}. Kèo vẫn được giữ nguyên dưới dạng kèo sân ngoài hệ thống để Host chủ động đổi sân hoặc giờ chơi.
                </div>
              )}

              {match.approvalMode === 'AUTO_CRITERIA' && match.approvalCriteria && (
                <div className={detailStyles.criteriaSummary}>
                  <div className={detailStyles.criteriaSummaryTitle}>Tiêu chí duyệt tự động</div>
                  <div className={detailStyles.criteriaChips}>
                    {match.approvalCriteria.requireSkillMatch && (
                      <span className={detailStyles.criteriaChip}>Khớp trình độ 7 bậc</span>
                    )}
                    {match.approvalCriteria.minExperienceMonths != null && (
                      <span className={detailStyles.criteriaChip}>
                        Kinh nghiệm ≥ {match.approvalCriteria.minExperienceMonths} tháng
                      </span>
                    )}
                    {match.approvalCriteria.minTrustScore != null && (
                      <span className={detailStyles.criteriaChip}>
                        TrustScore ≥ {match.approvalCriteria.minTrustScore}
                      </span>
                    )}
                    {match.approvalCriteria.minCompletedMatches != null && (
                      <span className={detailStyles.criteriaChip}>
                        Đã hoàn thành ≥ {match.approvalCriteria.minCompletedMatches} kèo
                      </span>
                    )}
                    {match.approvalCriteria.requireGenderMatch && (
                      <span className={detailStyles.criteriaChip}>Khớp giới tính</span>
                    )}
                    <span className={detailStyles.criteriaChip}>
                      Chưa đạt: {match.approvalCriteria.fallbackToManual ? 'Chờ Host duyệt tay' : 'Từ chối tự động'}
                    </span>
                  </div>
                </div>
              )}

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
                <div className={detailStyles.hostActions}>
                  {match.status === 'COMPLETED' ? (
                    <div className={detailStyles.completedBanner}>
                      Kèo đấu đã hoàn tất (điểm danh &amp; TrustScore đã được chốt)
                    </div>
                  ) : match.status !== 'CANCELLED' ? (
                    <>
                      <button
                        onClick={handleComplete}
                        disabled={completeMutation.isPending}
                        className={detailStyles.completeBtn}
                      >
                        {completeMutation.isPending ? 'Đang chốt kèo...' : 'Hoàn tất kèo & Chốt TrustScore'}
                      </button>
                      <button
                        onClick={handleCancel}
                        className="match-detail-cancel-btn"
                      >
                        Hủy kèo đấu
                      </button>
                    </>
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
                  ) : match.status === 'COMPLETED' ? (
                    <div className={detailStyles.completedBanner}>
                      Kèo đấu này đã hoàn tất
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
                {isCountHiddenForViewer
                  ? `Thành viên (${match.isFull || match.status === 'FULL' ? 'Đã đủ chỗ' : 'Còn chỗ'})`
                  : `Thành viên đã tham gia (${approvedPlayers.length + 1}/${match.maxPlayers})`}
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

                {isCountHiddenForViewer ? (
                  <div className={detailStyles.hiddenRosterNotice}>
                    Host đang ẩn số lượng và danh sách người tham gia kèo này.
                  </div>
                ) : (
                  /* Other Approved Players */
                  approvedPlayers.map((player) => (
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
                        {isHost && !isClosedMatch && (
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
                  ))
                )}
              </div>

              {/* Add External Player (Host view only) */}
              {isHost && !isClosedMatch && (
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
                      <div key={request.userId} className={detailStyles.applicantCard}>
                        <div className={detailStyles.applicantTop}>
                          <span className="match-detail-player-name">{request.userName}</span>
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

                        <div className={detailStyles.applicantStats}>
                          {request.trustScore != null && (
                            <span className={detailStyles.statPill}>
                              Uy tín: {request.trustScore.toFixed(0)}/100
                            </span>
                          )}
                          {request.completedMatchesCount != null && (
                            <span className={detailStyles.statPill}>
                              {request.completedMatchesCount} kèo hoàn thành
                            </span>
                          )}
                          {request.noShowCount != null && request.noShowCount > 0 && (
                            <span className={detailStyles.statPill}>
                              Vắng: {request.noShowCount}
                            </span>
                          )}
                          {request.sportsLevel && (
                            <span className={detailStyles.statPill}>Trình: {request.sportsLevel}</span>
                          )}
                          {request.experienceMonths != null && (
                            <span className={detailStyles.statPill}>
                              KN: {request.experienceMonths} tháng
                            </span>
                          )}
                        </div>

                        {request.autoApprovalNotes && (
                          <div className={detailStyles.autoNote}>
                            Ghi chú tự duyệt: {request.autoApprovalNotes}
                          </div>
                        )}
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
