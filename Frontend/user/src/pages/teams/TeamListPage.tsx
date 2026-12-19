import { useState, useEffect, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { Users, Plus, MapPin, Award, Check, Search } from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import axiosClient from '../../api/axiosClient';
import { useSportCategories } from '../../hooks/queries/usePublicQueries';
import { useToast } from '../../context/ToastContext';
import { getCurrentUserId } from '../../utils/auth';
import { getAccessToken } from '../../utils/authSession';
import { getApiErrorMessage, type ApiMessageResponse, type ApiResponse, type TeamDto } from '../../types';
import styles from './Teams.module.css';

export default function TeamListPage() {
  const navigate = useNavigate();
  const { toast } = useToast();
  const { data: sportsData = [] } = useSportCategories();
  const [activeTab, setActiveTab] = useState<'all' | 'my'>('all');
  const [teams, setTeams] = useState<TeamDto[]>([]);
  const [myTeams, setMyTeams] = useState<TeamDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [sportFilter, setSportFilter] = useState('');
  const [levelFilter, setLevelFilter] = useState('');

  const [showCreateModal, setShowCreateModal] = useState(false);
  const [newTeamName, setNewTeamName] = useState('');
  const [newTeamDesc, setNewTeamDesc] = useState('');
  const [newTeamSport, setNewTeamSport] = useState('Cầu lông');
  const [newTeamLevel, setNewTeamLevel] = useState('Trung bình');
  const [newTeamLocation, setNewTeamLocation] = useState('Quận 7');
  const [submitting, setSubmitting] = useState(false);

  const token = getAccessToken();
  const currentUserId = getCurrentUserId();

  const fetchTeams = useCallback(async () => {
    try {
      const res = (await axiosClient.get(
        `/teams?sportType=${encodeURIComponent(sportFilter)}&skillLevel=${encodeURIComponent(levelFilter)}`,
      )) as unknown as ApiResponse<TeamDto[]>;
      if (res.isSuccess) {
        setTeams(res.data ?? []);
      }
    } catch (err) {
      console.error('Error loading teams:', err);
    } finally {
      setLoading(false);
    }
  }, [sportFilter, levelFilter]);

  const fetchMyTeams = useCallback(async () => {
    if (!token) return;
    try {
      const res = (await axiosClient.get('/teams/my-teams')) as unknown as ApiResponse<TeamDto[]>;
      if (res.isSuccess) {
        setMyTeams(res.data ?? []);
      }
    } catch (err) {
      console.error('Error loading my teams:', err);
    }
  }, [token]);

  useEffect(() => {
    let active = true;
    axiosClient
      .get(`/teams?sportType=${encodeURIComponent(sportFilter)}&skillLevel=${encodeURIComponent(levelFilter)}`)
      .then((raw) => {
        const res = raw as unknown as ApiResponse<TeamDto[]>;
        if (active && res.isSuccess) {
          setTeams(res.data ?? []);
        }
      })
      .catch((err) => {
        console.error('Error loading teams:', err);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [sportFilter, levelFilter]);

  useEffect(() => {
    if (activeTab !== 'my' || !token) return;
    let active = true;
    axiosClient
      .get('/teams/my-teams')
      .then((raw) => {
        const res = raw as unknown as ApiResponse<TeamDto[]>;
        if (active && res.isSuccess) {
          setMyTeams(res.data ?? []);
        }
      })
      .catch((err) => {
        console.error('Error loading my teams:', err);
      });
    return () => {
      active = false;
    };
  }, [activeTab, token]);

  const handleJoinTeam = async (e: React.MouseEvent, teamId: string) => {
    e.stopPropagation();
    if (!token) {
      toast.warning('Vui lòng đăng nhập để gia nhập đội nhóm!');
      navigate('/login');
      return;
    }

    try {
      const res = (await axiosClient.post(`/teams/${teamId}/join`)) as unknown as ApiMessageResponse;
      if (res.isSuccess) {
        toast.success('Đã gửi yêu cầu tham gia đội nhóm thành công. Vui lòng chờ đội trưởng phê duyệt!');
        void fetchTeams();
        void fetchMyTeams();
      }
    } catch (error: unknown) {
      toast.error('Lỗi khi tham gia đội: ' + getApiErrorMessage(error));
    }
  };

  const handleCreateTeam = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newTeamName.trim()) {
      toast.warning('Tên đội nhóm không được để trống!');
      return;
    }

    setSubmitting(true);
    try {
      const res = (await axiosClient.post('/teams', {
        name: newTeamName,
        description: newTeamDesc,
        sportType: newTeamSport,
        skillLevel: newTeamLevel,
        location: newTeamLocation,
        avatarUrl: 'https://images.unsplash.com/photo-1541252260730-0412e8e2108e?w=150&auto=format&fit=crop&q=60',
      })) as unknown as ApiMessageResponse;

      if (res.isSuccess) {
        toast.success('Tạo đội nhóm thành công!');
        setShowCreateModal(false);
        setNewTeamName('');
        setNewTeamDesc('');
        void fetchTeams();
        setActiveTab('my');
      }
    } catch (err: unknown) {
      toast.error('Lỗi tạo đội nhóm: ' + getApiErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const displayedTeams = (activeTab === 'all' ? teams : myTeams).filter(
    (t) =>
      t.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      (t.description && t.description.toLowerCase().includes(searchTerm.toLowerCase())),
  );

  return (
    <MainLayout>
      <div className={styles.listContainer}>
        {/* Header Block */}
        <div className={styles.headerRow}>
          <div>
            <h1 className={styles.pageTitle}>Đội Nhóm &amp; Câu Lạc Bộ</h1>
            <p className={styles.pageSubtitle}>
              Nơi kết nối các cộng đồng thể thao, cùng tập luyện và thi đấu giao lưu.
            </p>
          </div>

          {token && (
            <button type="button" onClick={() => setShowCreateModal(true)} className={styles.createBtn}>
              <Plus size={18} />
              Tạo đội của bạn
            </button>
          )}
        </div>

        {/* Tab Toggle & Search Filters */}
        <div className={styles.filterCard}>
          <div className={styles.filterTopBar}>
            <div className={styles.tabsGroup}>
              <button
                type="button"
                onClick={() => setActiveTab('all')}
                className={`${styles.tabBtn} ${activeTab === 'all' ? styles.tabBtnActive : ''}`}
              >
                Khám phá đội nhóm
              </button>
              {token && (
                <button
                  type="button"
                  onClick={() => setActiveTab('my')}
                  className={`${styles.tabBtn} ${activeTab === 'my' ? styles.tabBtnActive : ''}`}
                >
                  Đội nhóm của tôi
                </button>
              )}
            </div>

            <div className={styles.searchWrap}>
              <input
                type="text"
                placeholder="Tìm tên đội nhóm..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                className={styles.searchInput}
              />
              <Search size={16} color="#94a3b8" className={styles.searchIcon} />
            </div>
          </div>

          <div className={styles.quickFiltersRow}>
            <div className={styles.filterSelectGroup}>
              <span className={styles.filterLabel}>Bộ môn:</span>
              <select
                value={sportFilter}
                onChange={(e) => setSportFilter(e.target.value)}
                className={styles.filterSelect}
              >
                <option value="">Tất cả môn</option>
                {sportsData.map((cat) => (
                  <option key={cat.id || cat.name} value={cat.name}>
                    {cat.name}
                  </option>
                ))}
              </select>
            </div>

            <div className={styles.filterSelectGroup}>
              <span className={styles.filterLabel}>Trình độ:</span>
              <select
                value={levelFilter}
                onChange={(e) => setLevelFilter(e.target.value)}
                className={styles.filterSelect}
              >
                <option value="">Tất cả trình độ</option>
                <option value="Mới chơi">Mới chơi</option>
                <option value="Trung bình">Trung bình</option>
                <option value="Nâng cao">Nâng cao</option>
              </select>
            </div>
          </div>
        </div>

        {/* Teams Grid */}
        {loading ? (
          <div className={styles.loadingText}>Đang tải danh sách đội nhóm...</div>
        ) : displayedTeams.length === 0 ? (
          <div className={styles.emptyCard}>
            <Users size={48} className={styles.emptyIcon} />
            <h3 className={styles.emptyTitle}>Chưa có nhóm nào</h3>
            <p className={styles.emptyDesc}>
              Hãy thay đổi bộ lọc hoặc tự tạo đội nhóm thể thao của riêng mình nhé!
            </p>
          </div>
        ) : (
          <div className={styles.teamsGrid}>
            {displayedTeams.map((team) => {
              const userRole = currentUserId
                ? team.members?.find((m) => m.userId === currentUserId) ?? null
                : null;

              return (
                <div
                  key={team.id}
                  role="button"
                  tabIndex={0}
                  onClick={() => navigate(`/teams/${team.id}`)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter' || e.key === ' ') {
                      e.preventDefault();
                      navigate(`/teams/${team.id}`);
                    }
                  }}
                  className={styles.teamCard}
                >
                  <div>
                    <div className={styles.cardTopRow}>
                      <span className={styles.sportTag}>
                        {team.sportType?.toUpperCase() || 'CHƯA PHÂN LOẠI'}
                      </span>
                      <span className={styles.skillText}>
                        <Award size={14} />
                        {team.skillLevel || 'Mọi cấp độ'}
                      </span>
                    </div>

                    <h3 className={styles.teamName}>{team.name}</h3>
                    <p className={styles.teamDesc}>
                      {team.description || 'Chưa có mô tả chi tiết cho nhóm này.'}
                    </p>

                    <div className={styles.metaLine}>
                      <MapPin size={14} color="#94a3b8" />
                      <span>{team.location || 'Chưa cập nhật khu vực'}</span>
                    </div>

                    <div className={styles.metaLineLast}>
                      <Users size={14} color="#94a3b8" />
                      <span>
                        Sáng lập: <strong>{team.creatorName}</strong>
                      </span>
                    </div>
                  </div>

                  <div className={styles.cardFooter}>
                    <div className={styles.memberStat}>
                      <span className={styles.memberStatLabel}>Thành viên</span>
                      <strong className={styles.memberStatValue}>{team.memberCount} thành viên</strong>
                    </div>

                    {userRole ? (
                      <span
                        className={`${styles.statusBadge} ${
                          userRole.status === 'APPROVED' ? styles.statusApproved : styles.statusPending
                        }`}
                      >
                        {userRole.status === 'APPROVED' ? (
                          <>
                            <Check size={14} />
                            Đã tham gia
                          </>
                        ) : (
                          'Đang chờ duyệt'
                        )}
                      </span>
                    ) : (
                      <button
                        type="button"
                        onClick={(e) => handleJoinTeam(e, team.id)}
                        className={styles.joinBtn}
                      >
                        Gia nhập
                      </button>
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        )}

        {/* Modal: Create Team */}
        {showCreateModal && (
          <div className={styles.modalOverlay}>
            <div className={styles.modalCard}>
              <h2 className={styles.modalTitle}>Tạo đội nhóm thể thao mới</h2>
              <p className={styles.modalSubtitle}>
                Bắt đầu xây dựng cộng đồng thể thao của riêng bạn ngay hôm nay.
              </p>

              <form onSubmit={handleCreateTeam}>
                <div className={styles.formGroup}>
                  <label className={styles.formLabel}>Tên đội nhóm *</label>
                  <input
                    type="text"
                    required
                    placeholder="VD: Cầu Lông Sân Kỳ Hòa Q10"
                    value={newTeamName}
                    onChange={(e) => setNewTeamName(e.target.value)}
                    className={styles.formInput}
                  />
                </div>

                <div className={styles.formGroup}>
                  <label className={styles.formLabel}>Mô tả ngắn</label>
                  <textarea
                    placeholder="Giới thiệu mục tiêu nhóm, lịch sinh hoạt..."
                    value={newTeamDesc}
                    onChange={(e) => setNewTeamDesc(e.target.value)}
                    rows={3}
                    className={styles.formTextarea}
                  />
                </div>

                <div className={styles.formTwoCol}>
                  <div>
                    <label className={styles.formLabel}>Bộ môn chính</label>
                    <select
                      value={newTeamSport}
                      onChange={(e) => setNewTeamSport(e.target.value)}
                      className={styles.formSelect}
                    >
                      {sportsData.map((cat) => (
                        <option key={cat.id || cat.name} value={cat.name}>
                          {cat.name}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div>
                    <label className={styles.formLabel}>Trình độ đề xuất</label>
                    <select
                      value={newTeamLevel}
                      onChange={(e) => setNewTeamLevel(e.target.value)}
                      className={styles.formSelect}
                    >
                      <option value="Mọi cấp độ">Mọi cấp độ</option>
                      <option value="Mới chơi">Mới chơi</option>
                      <option value="Trung bình">Trung bình</option>
                      <option value="Nâng cao">Nâng cao</option>
                    </select>
                  </div>
                </div>

                <div className={styles.formGroupLarge}>
                  <label className={styles.formLabel}>Khu vực hoạt động</label>
                  <input
                    type="text"
                    placeholder="VD: Quận 7, TP.HCM"
                    value={newTeamLocation}
                    onChange={(e) => setNewTeamLocation(e.target.value)}
                    className={styles.formInput}
                  />
                </div>

                <div className={styles.modalActions}>
                  <button
                    type="button"
                    onClick={() => setShowCreateModal(false)}
                    className={styles.cancelBtn}
                  >
                    Hủy
                  </button>
                  <button type="submit" disabled={submitting} className={styles.confirmBtn}>
                    {submitting ? 'Đang tạo...' : 'Xác nhận tạo'}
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
