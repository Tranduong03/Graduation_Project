import { useEffect, useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { jwtDecode } from 'jwt-decode';
import { 
  ArrowLeft, Camera, Edit2, ShieldCheck, 
  ChevronRight, Check, Award, Phone, Cake, Mars, Venus
} from 'lucide-react';
import MainLayout from '../../components/layout/MainLayout';
import axiosClient from '../../api/axiosClient';
import { isValidPhone, isValidFullName } from '../../utils/validation';
import FormError from '../../components/ui/FormError';
import { useTabDirection, TabUnderline, TabContentSlider } from '../../components/ui/AnimatedTabs';
import PhysicalStatsSection from '../../components/profile/PhysicalStatsSection';
import PersonalizationSection from '../../components/profile/PersonalizationSection';
import { toBackendGender, toDisplayGender } from '../../constants/skillLevels';
import { getApiErrorMessage, type TokenResponse, type ApiResponse, type UserProfileDbDto } from '../../types';
import { BrandLogo, CourtLinesPattern } from './components/ProfileDecorations';
import ProfileConnectionsTab from './components/ProfileConnectionsTab';

interface JwtPayload {
  sub: string;
  email?: string;
  unique_name?: string;
  FullName?: string;
  AvatarUrl?: string;
  Phone?: string;
  birthYear?: string;
  BirthYear?: string;
  Gender?: string;
  gender?: string;
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'?: string | string[];
  exp: number;
}

interface UserInfo {
  id: string;
  name: string;
  email: string;
  username: string;
  avatar: string;
  phone: string;
  dob: string;
  gender: string;
  roles: string[];
}

export default function ProfilePage() {
  const navigate = useNavigate();
  const [user, setUser] = useState<UserInfo | null>(null);
  type ProfileTab = 'overview' | 'links';
  const tabsOrder: ProfileTab[] = ['overview', 'links'];
  const { activeTab, direction, changeTab } = useTabDirection<ProfileTab>('overview', tabsOrder);
  const tabTransition = { type: 'tween' as const, ease: 'easeOut' as const, duration: 0.22 };

  // Interactive profile states
  const [name, setName] = useState('Username');
  const [email, setEmail] = useState('Chưa cập nhật email');
  const [phone, setPhone] = useState('Chưa cập nhật');
  const [birthYear, setBirthYear] = useState('2026');
  const [gender, setGender] = useState('Chọn giới tính');
  
  // Overview Tab states
  const [height, setHeight] = useState(170);
  const [weight, setWeight] = useState(60);
  const [specialNotes, setSpecialNotes] = useState('Chưa có ghi chú đặc biệt');
  
  const [favPosition, setFavPosition] = useState('Chưa cập nhật');
  const [sportsLevel, setSportsLevel] = useState('Chưa cập nhật');
  const [experienceMonths, setExperienceMonths] = useState<number | ''>('');
  const [goals, setGoals] = useState('Chưa cập nhật');
  const [frequency, setFrequency] = useState('Chưa cập nhật');
  const [trustScore, setTrustScore] = useState<number>(100);
  const [completedMatchesCount, setCompletedMatchesCount] = useState<number>(0);
  const [noShowCount, setNoShowCount] = useState<number>(0);

  // Editing toggle states
  const [isEditingProfile, setIsEditingProfile] = useState(false);
  const [isEditingPhysical, setIsEditingPhysical] = useState(false);
  const [isEditingPersonalization, setIsEditingPersonalization] = useState(false);
  const [isEditingNotes, setIsEditingNotes] = useState(false);
  const [validationError, setValidationError] = useState('');

  useEffect(() => {
    const token = localStorage.getItem('token');
    if (!token) {
      navigate('/account');
      return;
    }

    try {
      const decoded = jwtDecode<JwtPayload>(token);
      const hasRefreshToken = !!localStorage.getItem('refreshToken');
      if (decoded.exp * 1000 < Date.now() && !hasRefreshToken) {
        throw new Error('expired');
      }
    } catch {
      localStorage.removeItem('token');
      localStorage.removeItem('refreshToken');
      navigate('/account');
      return;
    }

    // Call refresh-token using axiosClient so the interceptor handles refresh automatically if needed
    axiosClient.post('/auth/refresh-token')
      .then((resObj) => {
        const res = resObj as unknown as TokenResponse & { Token?: string };
        const freshToken = res.token || res.Token;
        if (freshToken) {
          localStorage.setItem('token', freshToken);
          return freshToken;
        }
        return token;
      })
      .catch(() => token)
      .then(finalToken => {
        try {
          const decoded = jwtDecode<JwtPayload>(finalToken);
          const rawRole = decoded['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
          const roles = Array.isArray(rawRole) ? rawRole : rawRole ? [rawRole] : ['Default'];
          
          const userPhone = decoded.Phone || 'Chưa cập nhật';
          const userBirthYear = decoded.BirthYear || decoded.birthYear || '2026';
          const userGender = decoded.Gender || decoded.gender || 'Chọn giới tính';

          setUser({
            id: decoded.sub,
            name: decoded.FullName || decoded.unique_name || 'Username',
            email: decoded.email || 'Chưa cập nhật email',
            username: decoded.unique_name || 'Username',
            avatar: decoded.AvatarUrl || '',
            phone: userPhone,
            dob: userBirthYear,
            gender: userGender,
            roles,
          });

          // Sync database claims with editable states
          setName(decoded.FullName || decoded.unique_name || 'Username');
          setEmail(decoded.email || 'Chưa cập nhật email');
          setPhone(userPhone);
          setBirthYear(userBirthYear);
          setGender(userGender);

          // Fetch extra profile properties from DB
          axiosClient.get('/users/profile')
            .then((resObj) => {
              const res = resObj as unknown as ApiResponse<UserProfileDbDto>;
              if (res && res.isSuccess && res.data) {
                const data = res.data;
                if (data.height) setHeight(data.height);
                if (data.weight) setWeight(data.weight);
                if (data.specialNotes) setSpecialNotes(data.specialNotes);
                if (data.favPosition) setFavPosition(data.favPosition);
                if (data.sportsLevel) setSportsLevel(data.sportsLevel);
                if (data.experienceMonths !== null && data.experienceMonths !== undefined) {
                  setExperienceMonths(data.experienceMonths);
                }
                if (data.gender) setGender(toDisplayGender(data.gender));
                if (data.trustScore !== undefined) setTrustScore(data.trustScore);
                if (data.completedMatchesCount !== undefined) {
                  setCompletedMatchesCount(data.completedMatchesCount);
                }
                if (data.noShowCount !== undefined) setNoShowCount(data.noShowCount);
                if (data.goals) setGoals(data.goals);
                if (data.frequency) setFrequency(data.frequency);
              }
            })
            .catch(err => console.error("Error loading user profile:", err));
        } catch {
          localStorage.removeItem('token');
          navigate('/account');
        }
      });
  }, [navigate]);

  if (!user) return null;

  const isOwner = user.roles.some(r => r === 'Owner' || r === 'owner');

  const updateProfileOnBackend = async (fields: Partial<UserProfileDbDto> & { fullName?: string; phone?: string | null }): Promise<boolean> => {
    try {
      await axiosClient.put('/users/profile', fields);
      return true;
    } catch (err) {
      setValidationError(getApiErrorMessage(err));
      console.error("Error updating profile", err);
      return false;
    }
  };

  const handleSaveProfile = async () => {
    setValidationError('');

    if (!isValidFullName(name)) {
      setValidationError('Họ và tên phải từ 2 ký tự trở lên');
      return;
    }

    if (phone && phone !== 'Chưa cập nhật' && !isValidPhone(phone)) {
      setValidationError('Số điện thoại không đúng định dạng');
      return;
    }

    const ok = await updateProfileOnBackend({
      fullName: name,
      phone: phone === 'Chưa cập nhật' ? null : phone,
      gender: toBackendGender(gender),
    });
    if (ok) {
      setIsEditingProfile(false);
    }
  };

  const handleSavePhysical = async () => {
    await updateProfileOnBackend({
      height,
      weight
    });
  };

  const handleSavePersonalization = async () => {
    await updateProfileOnBackend({
      favPosition,
      sportsLevel: sportsLevel === 'Chưa cập nhật' ? null : sportsLevel,
      experienceMonths: experienceMonths === '' ? null : Number(experienceMonths),
      goals,
      frequency
    });
  };

  const handleSaveNotes = async (notes: string) => {
    setSpecialNotes(notes);
    setIsEditingNotes(false);
    await updateProfileOnBackend({
      specialNotes: notes
    });
  };



  // BMI calculation
  const heightInMeters = height / 100;
  const bmiValue = heightInMeters > 0 ? (weight / (heightInMeters * heightInMeters)) : 0;
  const bmi = bmiValue > 0 ? bmiValue.toFixed(1) : '0.0';
  
  let bmiStatus = 'Bình thường';
  let bmiClass = 'bmi-normal';
  if (bmiValue < 18.5) {
    bmiStatus = 'Gầy';
    bmiClass = 'bmi-underweight';
  } else if (bmiValue >= 18.5 && bmiValue < 25) {
    bmiStatus = 'Bình thường';
    bmiClass = 'bmi-normal';
  } else if (bmiValue >= 25 && bmiValue < 30) {
    bmiStatus = 'Thừa cân';
    bmiClass = 'bmi-overweight';
  } else if (bmiValue >= 30) {
    bmiStatus = 'Béo phì';
    bmiClass = 'bmi-obese';
  }

  return (
    <MainLayout>
      <div className="profile-container">
        
        {/* Banner Area */}
        <div className="profile-banner-area">
          <div className="profile-banner-gradient" />
          <CourtLinesPattern />
          
          {/* Header Actions */}
          <div className="profile-banner-header">
            <button className="banner-action-btn back-btn" onClick={() => navigate(-1)} aria-label="Quay lại">
              <ArrowLeft size={20} />
            </button>
            <BrandLogo />
            <button className="banner-action-btn camera-btn" aria-label="Đổi ảnh bìa">
              <Camera size={20} />
            </button>
          </div>
        </div>

        {/* Profile Card Overlay */}
        <div className="profile-card-container">
          <div className="profile-card-glass">
            {/* Absolute Edit Profile Button at the Top Right of the Glass Card */}
            <button 
              onClick={() => {
                setValidationError('');
                setIsEditingProfile(!isEditingProfile);
              }} 
              className={`profile-glass-edit-btn ${isEditingProfile ? 'active' : ''}`}
              aria-label="Chỉnh sửa thông tin cá nhân"
            >
              <Edit2 size={16} />
            </button>
            
            {/* Avatar Section */}
            <div className="profile-avatar-wrapper">
              <div className="profile-avatar-inner">
                {user.avatar ? (
                  <img src={user.avatar} alt={name} className="profile-avatar-img" />
                ) : (
                  <div className="profile-avatar-placeholder">
                    {name.charAt(0).toUpperCase()}
                  </div>
                )}
                <button className="profile-avatar-edit-btn" aria-label="Sửa ảnh đại diện">
                  <Camera size={12} />
                </button>
              </div>
            </div>

            {/* Username and Email (Subtle matte grey badge style) */}
            <div className="profile-identity">
              {isEditingProfile ? (
                <div className="profile-inline-edit-group">
                  <input 
                    type="text" 
                    value={name} 
                    onChange={(e) => setName(e.target.value)}
                    className="profile-edit-input"
                  />
                  <button onClick={handleSaveProfile} className="profile-save-badge-btn">
                    <Check size={14} />
                  </button>
                </div>
              ) : (
                <div className="profile-name-row">
                  <h2 className="profile-display-name">{name}</h2>
                </div>
              )}
              
              <div>
                <span className="profile-email-badge-green">
                  {email}
                </span>
              </div>
            </div>

            {/* Compact Metadata Row (3 items aligned inline) */}
            <div className="profile-quick-meta-row">
              <div className="meta-item">
                <Phone size={12} className="meta-icon" />
                {isEditingProfile ? (
                  <input 
                    type="text" 
                    value={phone} 
                    onChange={(e) => setPhone(e.target.value)} 
                    className="meta-input"
                  />
                ) : (
                  <span>{phone}</span>
                )}
              </div>
              <span className="meta-separator">•</span>
              <div className="meta-item">
                <Cake size={12} className="meta-icon" />
                {isEditingProfile ? (
                  <select 
                    value={birthYear} 
                    onChange={(e) => setBirthYear(e.target.value)} 
                    className="meta-select"
                  >
                    {Array.from({ length: 80 }, (_, i) => {
                      const yr = 2026 - i;
                      return <option key={yr} value={yr.toString()}>{yr}</option>;
                    })}
                  </select>
                ) : (
                  <span>{birthYear}</span>
                )}
              </div>
              <span className="meta-separator">•</span>
              <div className="meta-item">
                {gender === 'Nữ' ? <Venus size={12} className="meta-icon" /> : <Mars size={12} className="meta-icon" />}
                {isEditingProfile ? (
                  <select 
                    value={gender} 
                    onChange={(e) => setGender(e.target.value)} 
                    className="meta-select"
                  >
                    <option value="Chọn giới tính">Chọn giới tính</option>
                    <option value="Nam">Nam</option>
                    <option value="Nữ">Nữ</option>
                    <option value="Khác">Khác</option>
                  </select>
                ) : (
                  <span>{gender}</span>
                )}
              </div>
            {/* Quick Action to save Profile details if editing */}
            {isEditingProfile && (
              <>
                <FormError message={validationError} style={{ marginBottom: '10px' }} />
                <button onClick={handleSaveProfile} className="profile-save-all-btn">
                  Lưu thông tin liên hệ
                </button>
              </>
            )}
          </div>
        </div>

        {/* Tab Navigation (UserProfile Original Capsule Style with Slide Animation Highlight) */}
        <div className="profile-tabs-nav" style={{ position: 'relative' }}>
          <button 
            className={`profile-tab-button ${activeTab === 'overview' ? 'active' : ''}`}
            onClick={() => changeTab('overview')}
            style={{ position: 'relative', zIndex: 1 }}
          >
            Tổng quan
            {activeTab === 'overview' && (
              <TabUnderline
                layoutId="activeTabPill"
                color="#ffffff"
                height="100%"
                left={0}
                right={0}
                borderRadius="12px"
                bottom={0}
                style={{ zIndex: -1, boxShadow: '0 2px 8px rgba(0, 0, 0, 0.1)' }}
                transition={tabTransition}
              />
            )}
          </button>
          <button 
            className={`profile-tab-button ${activeTab === 'links' ? 'active' : ''}`}
            onClick={() => changeTab('links')}
            style={{ position: 'relative', zIndex: 1 }}
          >
            Liên kết
            {activeTab === 'links' && (
              <TabUnderline
                layoutId="activeTabPill"
                color="#ffffff"
                height="100%"
                left={0}
                right={0}
                borderRadius="12px"
                bottom={0}
                style={{ zIndex: -1, boxShadow: '0 2px 8px rgba(0, 0, 0, 0.1)' }}
                transition={tabTransition}
              />
            )}
          </button>
        </div>

        {/* Sliding Tab Body Wrapper */}
        <TabContentSlider 
          activeTab={activeTab} 
          direction={direction} 
          className="profile-tab-body-wrapper"
          transition={tabTransition}
          enableSwipe={true}
          tabs={tabsOrder}
          onTabChange={(tab) => changeTab(tab as ProfileTab)}
        >
              {activeTab === 'overview' ? (
                <div className="overview-tab-content">
                  
                  {/* Host Dashboard Banner (Repositioned to the top of overview body - UserProfile2 design) */}
                  {isOwner ? (
                    <div className="owner-quick-access-banner" style={{ marginBottom: '8px' }}>
                      <div className="owner-banner-left">
                        <div className="owner-banner-title">VAI TRÒ CHỦ SÂN</div>
                        <div className="owner-banner-desc">Bạn đang đăng nhập với quyền chủ sân. Quản lý sân và lịch đặt của bạn dễ dàng hơn.</div>
                      </div>
                      <div className="owner-banner-actions">
                        <Link to="/owner" className="owner-banner-btn primary">
                          Dashboard
                        </Link>
                        <Link to="/owner/venues" className="owner-banner-btn outline">
                          Cấu hình sân
                        </Link>
                      </div>
                    </div>
                  ) : (
                    <div className="owner-quick-access-banner placeholder-cta" style={{ marginBottom: '8px' }}>
                      <div className="owner-banner-left">
                        <div className="owner-banner-title">Bạn có sân thể thao?</div>
                        <div className="owner-banner-desc">Đăng ký trở thành đối tác chủ sân để tiếp cận hàng nghìn khách hàng tiềm năng.</div>
                      </div>
                      <Link to="/owner/onboarding" className="owner-banner-btn primary">
                        Đăng ký chủ sân
                      </Link>
                    </div>
                  )}

                  {/* Module 1: THÔNG TIN THỂ CHẤT */}
                  <PhysicalStatsSection
                    height={height}
                    setHeight={setHeight}
                    weight={weight}
                    setWeight={setWeight}
                    specialNotes={specialNotes}
                    setSpecialNotes={setSpecialNotes}
                    isEditingPhysical={isEditingPhysical}
                    setIsEditingPhysical={setIsEditingPhysical}
                    isEditingNotes={isEditingNotes}
                    setIsEditingNotes={setIsEditingNotes}
                    handleSavePhysical={handleSavePhysical}
                    handleSaveNotes={handleSaveNotes}
                    bmi={bmi}
                    bmiStatus={bmiStatus}
                    bmiClass={bmiClass}
                  />

                  {/* Module 2: CÁ NHÂN HÓA */}
                  <PersonalizationSection
                    favPosition={favPosition}
                    setFavPosition={setFavPosition}
                    sportsLevel={sportsLevel}
                    setSportsLevel={setSportsLevel}
                    experienceMonths={experienceMonths}
                    setExperienceMonths={setExperienceMonths}
                    goals={goals}
                    setGoals={setGoals}
                    frequency={frequency}
                    setFrequency={setFrequency}
                    trustScore={trustScore}
                    completedMatchesCount={completedMatchesCount}
                    noShowCount={noShowCount}
                    isEditingPersonalization={isEditingPersonalization}
                    setIsEditingPersonalization={setIsEditingPersonalization}
                    handleSavePersonalization={handleSavePersonalization}
                  />

                  {/* Extra Account Settings links */}
                  <div className="extra-settings-card">
                    <h4 className="extra-settings-title">CÀI ĐẶT HỆ THỐNG</h4>
                    <div className="settings-links-list">
                      <Link to="/settings" className="settings-link-item">
                        <div className="link-left">
                          <Award size={18} className="link-icon" />
                          <span>Cài đặt tài khoản</span>
                        </div>
                        <ChevronRight size={16} />
                      </Link>
                      <Link to="/settings/change-password" className="settings-link-item">
                        <div className="link-left">
                          <ShieldCheck size={18} className="link-icon" />
                          <span>Đổi mật khẩu</span>
                        </div>
                        <ChevronRight size={16} />
                      </Link>
                    </div>
                  </div>
                </div>
              ) : (
                <ProfileConnectionsTab />
              )}
        </TabContentSlider>

          <p className="profile-version-footer">SPORTCONNECT v1.2.0</p>
        </div>
      </div>
    </MainLayout>
  );
}
