import React, { useState, useEffect, useMemo } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { useMyBookings } from '../../hooks/queries/useBookingQueries';
import { useSportCategories } from '../../hooks/queries/usePublicQueries';
import { useCreateMatch } from '../../hooks/mutations/useMatchMutations';
import { Eye, EyeOff, Trash2, Plus } from 'lucide-react';
import SubPageHeader from '../../components/common/SubPageHeader';
import MainLayout from '../../components/layout/MainLayout';
import { useToast } from '../../context/ToastContext';
import {
  getApiErrorMessage,
  type BookingDto,
  type CreateMatchDto,
  type MatchApprovalCriteriaDto,
  type MatchApprovalMode,
} from '../../types';
import CreateMatchModals from './components/CreateMatchModals';
import MatchRequirementsSection, { TrophySvg } from './components/MatchRequirementsSection';
import MatchApprovalSection from './components/MatchApprovalSection';
import './matches.css';

const DEFAULT_APPROVAL_CRITERIA: MatchApprovalCriteriaDto = {
  requireSkillMatch: true,
  minExperienceMonths: null,
  minTrustScore: null,
  minCompletedMatches: null,
  requireGenderMatch: false,
  fallbackToManual: true,
};

interface GroupedMatchBooking extends BookingDto {
  courtNames: string[];
  bookingIds: string[];
  sportType?: string;
}

interface LocationOption {
  id: string;
  name: string;
}

// Helper for closest time block
function getClosestTimeOption(date: Date): string {
  const m = date.getMinutes();
  const h = date.getHours();
  if (m < 15) return `${h.toString().padStart(2, '0')}:00`;
  if (m < 45) return `${h.toString().padStart(2, '0')}:30`;
  const nextH = (h + 1) % 24;
  return `${nextH.toString().padStart(2, '0')}:00`;
}

// Helper to format booking display text concisely to prevent mobile layout overflow
function getBookingLabel(b?: BookingDto | null): string {
  if (!b) return '';
  try {
    const dStart = new Date(b.startTime);
    const dEnd = new Date(b.endTime);
    if (isNaN(dStart.getTime()) || isNaN(dEnd.getTime())) {
      return b.venueName || '';
    }
    const day = dStart.getDate().toString().padStart(2, '0');
    const month = (dStart.getMonth() + 1).toString().padStart(2, '0');
    const dateStr = `${day}/${month}`;
    const startStr = dStart.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
    const endStr = dEnd.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
    const venueName = b.venueName || 'Sân hệ thống';
    const truncatedVenue = venueName.length > 30 ? venueName.substring(0, 27) + '...' : venueName;
    return `${truncatedVenue} (${dateStr}, ${startStr}-${endStr})`;
  } catch {
    return b.venueName || '';
  }
}

export default function CreateMatchPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const preselectedBookingId = searchParams.get('bookingId');
  const [appliedPreselectedId, setAppliedPreselectedId] = useState<string | null>(null);
  const createMatchMutation = useCreateMatch();
  const { toast } = useToast();

  // Queries
  const { data: bookingsData, isLoading: bookingsLoading } = useMyBookings();
  const { data: sportsData = [] } = useSportCategories();

  // Filter bookings (Confirmed/pending status, up to 30 days ahead including monthly fixed sessions)
  const availableBookings = useMemo<GroupedMatchBooking[]>(() => {
    const bookings = bookingsData ?? [];
    const nowMs = new Date().getTime();
    const limitTime = nowMs + 30 * 24 * 60 * 60 * 1000;
    const filtered = bookings.filter((b) => {
      const bTime = new Date(b.startTime).getTime();
      return (
        (b.status === 'CONFIRMED' || b.status === 'PENDING') &&
        !b.hasMatch &&
        bTime > nowMs &&
        bTime <= limitTime
      );
    });

    const uniqueBookingsMap = new Map<string, GroupedMatchBooking>();
    filtered.forEach((b) => {
      const label = getBookingLabel(b);
      const existing = uniqueBookingsMap.get(label);
      if (!existing) {
        uniqueBookingsMap.set(label, {
          ...b,
          courtNames: [b.courtName],
          bookingIds: [b.id],
        });
      } else {
        if (b.courtName && !existing.courtNames.includes(b.courtName)) {
          existing.courtNames.push(b.courtName);
        }
        existing.bookingIds.push(b.id);
      }
    });
    return Array.from(uniqueBookingsMap.values());
  }, [bookingsData]);

  // Form states
  const [title, setTitle] = useState('');
  const [selectedBookingId, setSelectedBookingId] = useState('');
  const [isManual, setIsManual] = useState(false);
  const [isCourtInfoHidden, setIsCourtInfoHidden] = useState(false);

  // Manual Venue fields
  const [customVenueName, setCustomVenueName] = useState('');
  const [googleMapUrl, setGoogleMapUrl] = useState('');
  const [courtCount, setCourtCount] = useState<number>(1);
  const [customCourtName, setCustomCourtName] = useState('');

  // Location APIs
  const [provinces, setProvinces] = useState<LocationOption[]>([]);
  const [districts, setDistricts] = useState<LocationOption[]>([]);
  const [selectedProvinceCode, setSelectedProvinceCode] = useState('');
  const [selectedDistrictCode, setSelectedDistrictCode] = useState('');
  const [provinceName, setProvinceName] = useState('');
  const [districtName, setDistrictName] = useState('');

  // Date & Time (initialized cleanly on mount)
  const [dateStr, setDateStr] = useState(() => {
    const date = new Date();
    const year = date.getFullYear();
    const month = (date.getMonth() + 1).toString().padStart(2, '0');
    const day = date.getDate().toString().padStart(2, '0');
    return `${year}-${month}-${day}`;
  });
  const [startTimeOption, setStartTimeOption] = useState(() => getClosestTimeOption(new Date()));
  const [endTimeOption, setEndTimeOption] = useState(() =>
    getClosestTimeOption(new Date(new Date().getTime() + 90 * 60 * 1000)),
  );
  const [sportType, setSportType] = useState('');

  if (sportsData.length > 0 && !sportType) {
    setSportType(sportsData[0].name);
  }

  const durationText = useMemo(() => {
    if (!startTimeOption || !endTimeOption) return '0 giờ';
    const [sh, sm] = startTimeOption.split(':').map(Number);
    const [eh, em] = endTimeOption.split(':').map(Number);
    let diffMin = eh * 60 + em - (sh * 60 + sm);
    if (diffMin < 0) {
      diffMin += 24 * 60;
    }
    const hours = diffMin / 60;
    return `${hours.toFixed(1).replace('.0', '')} giờ`;
  }, [startTimeOption, endTimeOption]);

  // Requirements
  const [genderPreference, setGenderPreference] = useState<'ALL' | 'MALE' | 'FEMALE'>('ALL');
  const [maxPlayers, setMaxPlayers] = useState<number | ''>(4);

  // Fees
  const [maleFee, setMaleFee] = useState<number | ''>('');
  const [femaleFee, setFemaleFee] = useState<number | ''>('');
  const [feeVariance, setFeeVariance] = useState<number | ''>('');

  // Skill levels
  const [maleSkills, setMaleSkills] = useState<string[]>([]);
  const [femaleSkills, setFemaleSkills] = useState<string[]>([]);
  const [maleSkillNotes, setMaleSkillNotes] = useState('');
  const [femaleSkillNotes, setFemaleSkillNotes] = useState('');

  // Visibility & Auto-Approval rules
  const [showPlayerCount, setShowPlayerCount] = useState(true);
  const [approvalMode, setApprovalMode] = useState<MatchApprovalMode>('MANUAL');
  const [approvalCriteria, setApprovalCriteria] = useState<MatchApprovalCriteriaDto>(DEFAULT_APPROVAL_CRITERIA);

  // Modals
  const [showPreview, setShowPreview] = useState(false);
  const [showClearConfirm, setShowClearConfirm] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Populate time list (30-min intervals)
  const timeOptions: string[] = [];
  for (let h = 0; h < 24; h++) {
    const hStr = h.toString().padStart(2, '0');
    timeOptions.push(`${hStr}:00`);
    timeOptions.push(`${hStr}:30`);
  }

  // Fetch Provinces
  useEffect(() => {
    fetch('https://esgoo.net/api-tinhthanh/1/0.htm')
      .then((res) => res.json())
      .then((d: { error?: number; data?: LocationOption[] }) => {
        if (d.error === 0 && d.data) setProvinces(d.data);
      })
      .catch((e) => console.error('Fetch provinces error:', e));
  }, []);

  // Fetch Districts on Province Change
  useEffect(() => {
    if (!selectedProvinceCode) return;
    fetch(`https://esgoo.net/api-tinhthanh/2/${selectedProvinceCode}.htm`)
      .then((res) => res.json())
      .then((d: { error?: number; data?: LocationOption[] }) => {
        if (d.error === 0 && d.data) setDistricts(d.data);
      })
      .catch((e) => console.error('Fetch districts error:', e));
  }, [selectedProvinceCode]);

  // Handle system booking selection change
  const handleVenueChange = (bookingId: string) => {
    setSelectedBookingId(bookingId);
    if (bookingId === 'manual') {
      setIsManual(true);
      setCustomVenueName('');
      setCustomCourtName('');
      setCourtCount(1);
      setDateStr(new Date().toISOString().split('T')[0]);
      setStartTimeOption(getClosestTimeOption(new Date()));
      setEndTimeOption(getClosestTimeOption(new Date(Date.now() + 90 * 60 * 1000)));
    } else if (bookingId !== '') {
      setIsManual(false);
      const booking = availableBookings.find(b => b.id === bookingId);
      if (booking) {
        setCustomVenueName(booking.venueName);
        setCustomCourtName(booking.courtNames ? booking.courtNames.join(', ') : booking.courtName);
        setCourtCount(booking.courtNames ? booking.courtNames.length : 1);
        if (booking.startTime) {
          const sParts = booking.startTime.split('T');
          setDateStr(sParts[0]);
          setStartTimeOption(sParts[1].substring(0, 5));
        }
        if (booking.endTime) {
          const eParts = booking.endTime.split('T');
          setEndTimeOption(eParts[1].substring(0, 5));
        }
        if (booking.sportType) {
          setSportType(booking.sportType);
        }
      }
    } else {
      setIsManual(false);
      setCustomVenueName('');
      setCustomCourtName('');
      setCourtCount(1);
    }
  };

  if (
    preselectedBookingId &&
    appliedPreselectedId !== preselectedBookingId &&
    availableBookings.length > 0
  ) {
    setAppliedPreselectedId(preselectedBookingId);
    const matched = availableBookings.find(
      (b) => b.id === preselectedBookingId || b.bookingIds.includes(preselectedBookingId),
    );
    if (matched) {
      setSelectedBookingId(matched.id);
      setIsManual(false);
      setCustomVenueName(matched.venueName);
      setCustomCourtName(matched.courtNames ? matched.courtNames.join(', ') : matched.courtName);
      setCourtCount(matched.courtNames ? matched.courtNames.length : 1);
      if (matched.startTime) {
        const sParts = matched.startTime.split('T');
        setDateStr(sParts[0]);
        setStartTimeOption(sParts[1].substring(0, 5));
      }
      if (matched.endTime) {
        const eParts = matched.endTime.split('T');
        setEndTimeOption(eParts[1].substring(0, 5));
      }
      if (matched.sportType) {
        setSportType(matched.sportType);
      }
    }
  }

  const getSkillLevelSummary = () => {
    const parts = [];
    if (genderPreference === 'ALL' || genderPreference === 'MALE') {
      if (maleSkills.length > 0) {
        parts.push(`Nam: ${maleSkills.join(', ')}`);
      } else {
        parts.push('Nam: Tất cả');
      }
    }
    if (genderPreference === 'ALL' || genderPreference === 'FEMALE') {
      if (femaleSkills.length > 0) {
        parts.push(`Nữ: ${femaleSkills.join(', ')}`);
      } else {
        parts.push('Nữ: Tất cả');
      }
    }
    return parts.join(' | ');
  };

  const handleClearAll = () => {
    setTitle('');
    setSelectedBookingId('');
    setIsManual(false);
    setIsCourtInfoHidden(false);
    setCustomVenueName('');
    setCustomCourtName('');
    setGoogleMapUrl('');
    setCourtCount(1);
    setSelectedProvinceCode('');
    setSelectedDistrictCode('');
    setProvinceName('');
    setDistrictName('');
    setDateStr(new Date().toISOString().split('T')[0]);
    setStartTimeOption(getClosestTimeOption(new Date()));
    setEndTimeOption(getClosestTimeOption(new Date(Date.now() + 90 * 60 * 1000)));
    setGenderPreference('ALL');
    setMaxPlayers(4);
    setMaleFee('');
    setFemaleFee('');
    setFeeVariance('');
    setMaleSkills([]);
    setFemaleSkills([]);
    setMaleSkillNotes('');
    setFemaleSkillNotes('');
    setShowPlayerCount(true);
    setApprovalMode('MANUAL');
    setApprovalCriteria(DEFAULT_APPROVAL_CRITERIA);
    setShowClearConfirm(false);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) {
      toast.warning('Vui lòng điền Tiêu đề bài đăng');
      return;
    }
    if (!selectedBookingId) {
      toast.warning('Vui lòng chọn hoặc nhập tên sân');
      return;
    }
    if (isManual) {
      if (!customVenueName.trim()) {
        toast.warning('Vui lòng điền Tên sân');
        return;
      }
      if (!selectedProvinceCode) {
        toast.warning('Vui lòng chọn Tỉnh/Thành phố');
        return;
      }
      if (!selectedDistrictCode) {
        toast.warning('Vui lòng chọn Quận/Huyện');
        return;
      }
    }

    setIsSubmitting(true);
    try {
      const skillSummary = getSkillLevelSummary();
      const baseFee = genderPreference === 'FEMALE' ? (Number(femaleFee) || 0) : (Number(maleFee) || 0);

      const payload: CreateMatchDto = {
        title,
        skillLevel: skillSummary,
        maxPlayers: maxPlayers ? Number(maxPlayers) : 10,
        feePerPlayer: baseFee,
        genderPreference,
        maleFee: Number(maleFee) || 0,
        femaleFee: Number(femaleFee) || 0,
        feeVariance: Number(feeVariance) || 0,
        maleSkillLevels: maleSkills.join(','),
        femaleSkillLevels: femaleSkills.join(','),
        maleSkillNotes: maleSkillNotes || null,
        femaleSkillNotes: femaleSkillNotes || null,
        showPlayerCount,
        approvalMode,
        approvalCriteria: approvalMode === 'AUTO_CRITERIA' ? approvalCriteria : null,
      };

      if (isManual) {
        payload.bookingId = null;
        payload.customVenueName = customVenueName;
        const rawCourtName = customCourtName ? `${courtCount} sân - ${customCourtName}` : `${courtCount} sân`;
        payload.customCourtName = isCourtInfoHidden ? `[HIDDEN]${rawCourtName}` : rawCourtName;
        payload.customStartTime = `${dateStr}T${startTimeOption}:00`;
        payload.customEndTime = `${dateStr}T${endTimeOption}:00`;
        payload.sportType = sportType;
        payload.province = provinceName;
        payload.district = districtName;
        payload.googleMapUrl = googleMapUrl || null;
        payload.courtCount = courtCount;
      } else {
        payload.bookingId = selectedBookingId;
        payload.customVenueName = customVenueName;
        const rawCourtName = customCourtName ? `${courtCount} sân - ${customCourtName}` : `${courtCount} sân`;
        payload.customCourtName = isCourtInfoHidden ? `[HIDDEN]${rawCourtName}` : rawCourtName;
        payload.courtCount = courtCount;
      }

      await createMatchMutation.mutateAsync(payload);
      toast.success('Tạo kèo đấu thành công!');
      navigate('/matches');
    } catch (err: unknown) {
      toast.error('Lỗi tạo kèo đấu: ' + getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  const selectedBooking = availableBookings.find((b) => b.id === selectedBookingId);

  // Computed preview object matching MatchCard2 prop types
  const previewMatchData = {
    id: 'preview-id',
    title: title || 'Giao lưu thể thao cuối tuần',
    status: 'OPEN',
    startTime: `${dateStr}T${startTimeOption}:00`,
    endTime: `${dateStr}T${endTimeOption}:00`,
    venueName: isManual ? (customVenueName || 'Sân thuê ngoài') : (customVenueName || 'Sân hệ thống'),
    courtName: isManual
      ? (customCourtName ? `${courtCount} sân - ${customCourtName}` : `${courtCount} sân`)
      : (customCourtName || 'N/A'),
    venueAddress: isManual 
      ? (provinceName && districtName ? `${districtName}, ${provinceName}` : provinceName || '') 
      : String(selectedBooking?.venueAddress || ''),
    genderPreference: genderPreference,
    maleFee: Number(maleFee) || 0,
    femaleFee: Number(femaleFee) || 0,
    feeVariance: Number(feeVariance) || 0,
    maleSkillLevels: maleSkills.join(','),
    femaleSkillLevels: femaleSkills.join(','),
    currentPlayers: 1,
    maxPlayers: maxPlayers ? Number(maxPlayers) : 10,
    showPlayerCount,
    isPlayerCountHidden: !showPlayerCount,
    isFull: false,
    approvalMode,
    bookingId: isManual ? null : (selectedBookingId || null),
    bookingStatus: isManual ? null : (selectedBooking?.status || null),
    isVerifiedVenueBooking: !isManual && selectedBooking?.status === 'CONFIRMED',
    players: [],
    hostName: 'Bạn'
  };

  return (
    <MainLayout>
      <SubPageHeader title="Đăng tin tìm đối" />
      <div className="create-match-container">
        <p className="create-match-desc">
          Tạo trận đấu để tìm người chơi hoặc hoàn thành đội hình trận đấu.
        </p>
        <form onSubmit={handleSubmit} className="create-match-card">
          {/* Header Title with SVG icon */}
          <div className="create-match-section-title">
            <TrophySvg />
            <span>TẠO KÈO ĐẤU MỚI</span>
          </div>

          <div className="create-match-field">
            <label className="create-match-label">
              Tiêu đề <span className="create-match-required">*</span>
            </label>
            <input
              type="text"
              placeholder="Ví dụ: Tuyển vãng lai giao lưu cầu lông"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              className="create-match-input"
              required
            />
          </div>

          <hr className="create-match-divider" style={{ margin: '12px 0', border: 'none', borderTop: '1px solid #02713f' }} />

          {/* Section THÔNG TIN */}
          <div className="create-match-section-title" style={{ fontSize: 16 }}>
            <span>THÔNG TIN SÂN VÀ THỜI GIAN</span>
          </div>

          <div className="create-match-grid-2">
            {/* Tên sân */}
            <div className="create-match-field">
              <label className="create-match-label">
                Tên sân <span className="create-match-required">*</span>
              </label>
              {bookingsLoading ? (
                <div style={{ fontSize: 14, color: '#64748b' }}>Đang tải lịch đặt sân của bạn...</div>
              ) : (
                <select
                  value={selectedBookingId}
                  onChange={(e) => handleVenueChange(e.target.value)}
                  className="create-match-select"
                  required
                >
                  <option value="">-- Chọn lịch đặt sân từ hệ thống --</option>
                  {availableBookings.map((b, index: number) => (
                    <option
                      key={b.id}
                      value={b.id}
                      className={index % 2 === 0 ? 'booking-option-even' : 'booking-option-odd'}
                    >
                      {getBookingLabel(b)}
                    </option>
                  ))}
                  <option value="manual" style={{ fontWeight: 'bold', color: '#027140' }}>
                    + Nhập sân từ ngoài hệ thống
                  </option>
                </select>
              )}
            </div>

            {/* Input name for manual venue */}
            {isManual && (
              <div className="create-match-field">
                <label className="create-match-label">
                  Nhập tên sân ngoài <span className="create-match-required">*</span>
                </label>
                <input
                  type="text"
                  placeholder="Nhập tên sân đấu ngoài hệ thống..."
                  value={customVenueName}
                  onChange={(e) => setCustomVenueName(e.target.value)}
                  className="create-match-input"
                  required
                />
              </div>
            )}
          </div>

          {/* Địa chỉ sân */}
          <div className="create-match-field">
            <label className="create-match-label">
              Địa chỉ sân <span className="create-match-required">*</span>
            </label>
            {!isManual ? (
              <input
                type="text"
                value={selectedBooking ? selectedBooking.venueAddress : 'Vui lòng chọn sân từ hệ thống hoặc Tự nhập'}
                disabled
                className="create-match-input"
              />
            ) : (
              <div className="create-match-grid-2" style={{ marginBottom: 0 }}>
                <select
                  value={selectedProvinceCode}
                  onChange={(e) => {
                    const code = e.target.value;
                    setSelectedProvinceCode(code);
                    const opt = e.target.options[e.target.selectedIndex];
                    setProvinceName(code ? opt.text : '');
                    setDistricts([]);
                    setSelectedDistrictCode('');
                    setDistrictName('');
                  }}
                  className="create-match-select"
                  required
                >
                  <option value="">Chọn Tỉnh / Thành phố</option>
                  {provinces.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.name}
                    </option>
                  ))}
                </select>

                <select
                  value={selectedDistrictCode}
                  onChange={(e) => {
                    setSelectedDistrictCode(e.target.value);
                    const opt = e.target.options[e.target.selectedIndex];
                    setDistrictName(opt.text);
                  }}
                  className="create-match-select"
                  disabled={!selectedProvinceCode}
                  required
                >
                  <option value="">Chọn Quận / Huyện</option>
                  {districts.map((d) => (
                    <option key={d.id} value={d.id}>
                      {d.name}
                    </option>
                  ))}
                </select>
              </div>
            )}
          </div>

          <div className="create-match-grid-2">
            {/* Link Google Map */}
            <div className="create-match-field">
              <label className="create-match-label">Link Google MAP</label>
              <input
                type="url"
                placeholder="https://maps.google.com/..."
                value={googleMapUrl}
                onChange={(e) => setGoogleMapUrl(e.target.value)}
                disabled={!isManual}
                className="create-match-input"
              />
            </div>

            {/* Số sân và sân chi tiết */}
            <div className="create-match-court-row">
              <div className="create-match-field court-count-field">
                <label className="create-match-label">Số sân</label>
                {isManual ? (
                  <select
                    value={courtCount}
                    onChange={(e) => setCourtCount(Number(e.target.value))}
                    className="create-match-select"
                  >
                    <option value={1}>1 sân</option>
                    <option value={2}>2 sân</option>
                    <option value={3}>3 sân</option>
                    <option value={4}>4 sân</option>
                  </select>
                ) : (
                  <input
                    type={isCourtInfoHidden ? "password" : "text"}
                    value={`${courtCount} sân`}
                    disabled
                    className="create-match-input"
                    style={{ letterSpacing: isCourtInfoHidden ? '3px' : 'normal' }}
                  />
                )}
              </div>
              <div className="create-match-field court-name-field">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <label className="create-match-label">Sân chi tiết</label>
                  <button
                    type="button"
                    onClick={() => setIsCourtInfoHidden(!isCourtInfoHidden)}
                    style={{
                      background: 'none',
                      border: 'none',
                      cursor: 'pointer',
                      display: 'flex',
                      alignItems: 'center',
                      gap: 4,
                      color: isCourtInfoHidden ? '#ef4444' : '#027140',
                      fontSize: '13px',
                      fontWeight: 600,
                      padding: 0
                    }}
                    title={isCourtInfoHidden ? "Nhấp để hiển thị thông tin sân" : "Nhấp để ẩn thông tin sân đối với người khác"}
                  >
                    {isCourtInfoHidden ? <EyeOff size={16} /> : <Eye size={16} />}
                    {isCourtInfoHidden ? 'Ẩn' : 'Hiện'}
                  </button>
                </div>
                <input
                  type={isCourtInfoHidden ? "password" : "text"}
                  placeholder="Ví dụ: Sân 1..."
                  value={customCourtName}
                  onChange={(e) => setCustomCourtName(e.target.value)}
                  disabled={!isManual}
                  className="create-match-input"
                  style={{ letterSpacing: isCourtInfoHidden ? '3px' : 'normal' }}
                />
              </div>
            </div>
          </div>

          <div className="create-match-grid-3">
            {/* Ngày */}
            <div className="create-match-field">
              <label className="create-match-label">
                Ngày <span className="create-match-required">*</span>
              </label>
              <input
                type="date"
                value={dateStr}
                min={new Date().toISOString().split('T')[0]}
                onChange={(e) => setDateStr(e.target.value)}
                disabled={!isManual}
                className="create-match-input"
                required
              />
            </div>

            {/* Giờ bắt đầu */}
            <div className="create-match-field">
              <label className="create-match-label">
                Giờ bắt đầu <span className="create-match-required">*</span>
              </label>
              <select
                value={startTimeOption}
                onChange={(e) => setStartTimeOption(e.target.value)}
                disabled={!isManual}
                className="create-match-select"
                required
              >
                {timeOptions.map((opt) => (
                  <option key={opt} value={opt}>
                    {opt}
                  </option>
                ))}
              </select>
            </div>

            {/* Giờ kết thúc */}
            <div className="create-match-field">
              <label className="create-match-label">
                Giờ kết thúc <span className="create-match-required">*</span>
              </label>
              <select
                value={endTimeOption}
                onChange={(e) => setEndTimeOption(e.target.value)}
                disabled={!isManual}
                className="create-match-select"
                required
              >
                {timeOptions.map((opt) => (
                  <option key={opt} value={opt}>
                    {opt}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="create-match-grid-2">
            {/* Môn thể thao */}
            <div className="create-match-field">
              <label className="create-match-label">
                Môn thể thao <span className="create-match-required">*</span>
              </label>
              <select
                value={sportType}
                onChange={(e) => setSportType(e.target.value)}
                disabled={!isManual}
                className="create-match-select"
                required
              >
                {sportsData.map((sport) => (
                  <option key={sport.id || sport.name} value={sport.name}>
                    {sport.name}
                  </option>
                ))}
              </select>
            </div>

            {/* Tổng giờ chơi */}
            <div className="create-match-field">
              <label className="create-match-label">Tổng giờ chơi: <span className="create-match-duration-badge">{durationText}</span></label>
            </div>
          </div>

          <hr className="create-match-divider" />

          <MatchRequirementsSection
            genderPreference={genderPreference}
            setGenderPreference={setGenderPreference}
            maxPlayers={maxPlayers}
            setMaxPlayers={setMaxPlayers}
            maleFee={maleFee}
            setMaleFee={setMaleFee}
            femaleFee={femaleFee}
            setFemaleFee={setFemaleFee}
            feeVariance={feeVariance}
            setFeeVariance={setFeeVariance}
            maleSkills={maleSkills}
            setMaleSkills={setMaleSkills}
            femaleSkills={femaleSkills}
            setFemaleSkills={setFemaleSkills}
            maleSkillNotes={maleSkillNotes}
            setMaleSkillNotes={setMaleSkillNotes}
            femaleSkillNotes={femaleSkillNotes}
            setFemaleSkillNotes={setFemaleSkillNotes}
          />

          <hr className="create-match-divider" />

          <MatchApprovalSection
            showPlayerCount={showPlayerCount}
            setShowPlayerCount={setShowPlayerCount}
            approvalMode={approvalMode}
            setApprovalMode={setApprovalMode}
            criteria={approvalCriteria}
            setCriteria={setApprovalCriteria}
          />

          {/* Footer Actions */}
          <div className="create-match-footer">
            <button
              type="button"
              onClick={() => setShowPreview(true)}
              className="btn-preview"
            >
              <Eye size={18} />
              <span>Xem trước</span>
            </button>

            <button
              type="button"
              onClick={() => setShowClearConfirm(true)}
              className="btn-clear"
            >
              <Trash2 size={18} />
              <span>Xóa hết</span>
            </button>

            <button
              type="submit"
              disabled={isSubmitting}
              className="btn-submit"
            >
              <Plus size={18} />
              <span>{isSubmitting ? 'Đang đăng bài...' : 'Đăng bài'}</span>
            </button>
          </div>
        </form>

        <CreateMatchModals
          showPreview={showPreview}
          onClosePreview={() => setShowPreview(false)}
          previewMatchData={previewMatchData}
          showClearConfirm={showClearConfirm}
          onCloseClearConfirm={() => setShowClearConfirm(false)}
          onConfirmClear={handleClearAll}
        />
      </div>
    </MainLayout>
  );
}