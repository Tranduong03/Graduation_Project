import { useState, useEffect, useCallback } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { ArrowLeft, Users, MapPin, Award, Check, X, ShieldAlert, LogOut, CheckCircle } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import axiosClient from '../../api/axiosClient';
import { useToast } from '../../context/ToastContext';
import { getCurrentUserId } from '../../utils/auth';
import { getAccessToken } from '../../utils/authSession';
import { getApiErrorMessage, type ApiMessageResponse, type ApiResponse, type TeamDto } from '../../types';
import styles from './Teams.module.css';

export default function TeamDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { toast } = useToast();
  const [team, setTeam] = useState<TeamDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);

  const token = getAccessToken();
  const currentUserId = getCurrentUserId();

  const fetchTeamDetails = useCallback(async () => {
    if (!id) return;
    try {
      const res = (await axiosClient.get(`/teams/${id}`)) as unknown as ApiResponse<TeamDto>;
      if (res.isSuccess) {
        setTeam(res.data);
      }
    } catch (err) {
      console.error('Error loading team details:', err);
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    if (!id) return;
    let active = true;
    axiosClient
      .get(`/teams/${id}`)
      .then((raw) => {
        const res = raw as unknown as ApiResponse<TeamDto>;
        if (active && res.isSuccess) {
          setTeam(res.data);
        }
      })
      .catch((err) => {
        console.error('Error loading team details:', err);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [id]);

  const handleApprove = async (memberId: string) => {
    try {
      const res = (await axiosClient.put(`/teams/${id}/approve/${memberId}`)) as unknown as ApiMessageResponse;
      if (res.isSuccess) {
        toast.success('Đã duyệt thành viên thành công!');
        void fetchTeamDetails();
      }
    } catch (err: unknown) {
      toast.error('Lỗi phê duyệt: ' + getApiErrorMessage(err));
    }
  };

  const handleReject = async (memberId: string) => {
    if (!window.confirm('Bạn có chắc chắn muốn từ chối yêu cầu gia nhập này?')) return;
    try {
      const res = (await axiosClient.put(`/teams/${id}/reject/${memberId}`)) as unknown as ApiMessageResponse;
      if (res.isSuccess) {
        toast.success('Đã từ chối yêu cầu gia nhập!');
        void fetchTeamDetails();
      }
    } catch (err: unknown) {
      toast.error('Lỗi từ chối: ' + getApiErrorMessage(err));
    }
  };

  const handleLeaveTeam = async () => {
    if (!window.confirm('Bạn có chắc chắn muốn rời khỏi đội nhóm này?')) return;
    setSubmitting(true);
    try {
      const res = (await axiosClient.post(`/teams/${id}/leave`)) as unknown as ApiMessageResponse;
      if (res.isSuccess) {
        toast.success('Đã rời khỏi nhóm thành công!');
        void fetchTeamDetails();
      }
    } catch (err: unknown) {
      toast.error('Lỗi khi rời nhóm: ' + getApiErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleJoinTeam = async () => {
    if (!token) {
      toast.warning('Vui lòng đăng nhập để gia nhập!');
      navigate('/login');
      return;
    }

    setSubmitting(true);
    try {
      const res = (await axiosClient.post(`/teams/${id}/join`)) as unknown as ApiMessageResponse;
      if (res.isSuccess) {
        toast.success('Đã gửi yêu cầu gia nhập thành công!');
        void fetchTeamDetails();
      }
    } catch (err: unknown) {
      toast.error('Lỗi khi gia nhập: ' + getApiErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) {
    return (
      <MainLayout>
        <div className={styles.detailLoadingText}>Đang tải thông tin đội nhóm...</div>
      </MainLayout>
    );
  }

  if (!team) {
    return (
      <MainLayout>
        <div className={styles.notFoundCard}>
          <ShieldAlert size={48} className={styles.notFoundIcon} />
          <h2 className={styles.notFoundTitle}>Không tìm thấy đội nhóm</h2>
          <button type="button" onClick={() => navigate('/teams')} className={styles.notFoundBackBtn}>
            Quay lại
          </button>
        </div>
      </MainLayout>
    );
  }

  const isCaptain = currentUserId === team.creatorId;
  const userMembership = team.members?.find((m) => m.userId === currentUserId);

  const pendingRequests = team.members?.filter((m) => m.status === 'PENDING') ?? [];
  const approvedMembers = team.members?.filter((m) => m.status === 'APPROVED') ?? [];

  return (
    <MainLayout>
      <div className={styles.detailContainer}>
        <button type="button" onClick={() => navigate('/teams')} className={styles.backLinkBtn}>
          <ArrowLeft size={16} />
          Quay lại danh sách nhóm
        </button>

        {/* Team Cover Banner Card */}
        <div className={styles.bannerCard}>
          <div className={styles.bannerGradient} />

          <div className={styles.bannerBody}>
            <div className={styles.avatarOverlay}>{team.name[0]}</div>

            <div className={styles.bannerTitleRow}>
              <div>
                <h1 className={styles.detailTitle}>{team.name}</h1>

                <div className={styles.detailMetaRow}>
                  <span className={styles.sportTag}>{team.sportType || 'CHƯA PHÂN LOẠI'}</span>
                  <span className={styles.skillText}>
                    <Award size={14} />
                    Trình độ: <strong>{team.skillLevel || 'Mọi cấp độ'}</strong>
                  </span>
                  <span className={styles.skillText}>
                    <MapPin size={14} />
                    {team.location || 'Chưa rõ khu vực'}
                  </span>
                </div>
              </div>

              <div>
                {isCaptain ? (
                  <span className={styles.captainPill}>
                    <CheckCircle size={16} />
                    Đội trưởng
                  </span>
                ) : userMembership ? (
                  userMembership.status === 'APPROVED' ? (
                    <button
                      type="button"
                      onClick={handleLeaveTeam}
                      disabled={submitting}
                      className={styles.leaveBtn}
                    >
                      <LogOut size={16} />
                      Rời đội nhóm
                    </button>
                  ) : (
                    <span className={styles.pendingPill}>Đang chờ duyệt...</span>
                  )
                ) : (
                  <button
                    type="button"
                    onClick={handleJoinTeam}
                    disabled={submitting}
                    className={styles.requestJoinBtn}
                  >
                    Yêu cầu gia nhập
                  </button>
                )}
              </div>
            </div>

            <div className={styles.descBlock}>
              <h3 className={styles.descHeading}>Mô tả câu lạc bộ</h3>
              <p className={styles.descText}>
                {team.description || 'Đội nhóm chưa cập nhật mô tả chi tiết.'}
              </p>
            </div>
          </div>
        </div>

        {/* Members and Requests Section */}
        <div
          className={
            isCaptain && pendingRequests.length > 0 ? styles.membersLayoutSplit : styles.membersLayoutSingle
          }
        >
          <div className={styles.panelCard}>
            <h2 className={styles.panelHeading}>
              <Users size={20} color="#10b981" />
              Thành viên ({approvedMembers.length})
            </h2>

            <div className={styles.stackList}>
              {approvedMembers.map((member) => (
                <div key={member.userId} className={styles.memberRow}>
                  <div className={styles.memberInfo}>
                    <div
                      className={`${styles.memberAvatar} ${
                        member.role === 'CAPTAIN' ? styles.memberAvatarCaptain : styles.memberAvatarDefault
                      }`}
                    >
                      {member.userName[0]}
                    </div>
                    <div>
                      <strong className={styles.memberName}>{member.userName}</strong>
                      <div className={styles.memberJoinedDate}>
                        Đã tham gia {new Date(member.joinedAt).toLocaleDateString('vi-VN')}
                      </div>
                    </div>
                  </div>

                  <span
                    className={`${styles.roleBadge} ${
                      member.role === 'CAPTAIN' ? styles.roleBadgeCaptain : styles.roleBadgeMember
                    }`}
                  >
                    {member.role === 'CAPTAIN' ? 'ĐỘI TRƯỞNG' : 'THÀNH VIÊN'}
                  </span>
                </div>
              ))}
            </div>
          </div>

          {isCaptain && pendingRequests.length > 0 && (
            <div className={styles.panelCard}>
              <h2 className={styles.panelHeading}>Yêu cầu gia nhập ({pendingRequests.length})</h2>

              <div className={styles.stackList}>
                {pendingRequests.map((req) => (
                  <div key={req.userId} className={styles.requestCard}>
                    <div className={styles.requestInfo}>
                      <div className={styles.requestAvatar}>{req.userName[0]}</div>
                      <div>
                        <strong className={styles.requestName}>{req.userName}</strong>
                        <div className={styles.requestDate}>
                          Gửi lúc {new Date(req.joinedAt).toLocaleDateString('vi-VN')}
                        </div>
                      </div>
                    </div>

                    <div className={styles.requestActions}>
                      <button
                        type="button"
                        onClick={() => handleApprove(req.userId)}
                        className={styles.approveBtn}
                      >
                        <Check size={14} />
                        Duyệt
                      </button>
                      <button
                        type="button"
                        onClick={() => handleReject(req.userId)}
                        className={styles.rejectBtn}
                      >
                        <X size={14} />
                        Từ chối
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      </div>
    </MainLayout>
  );
}
