import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMyBookings } from '../../hooks/queries/useBookingQueries';
import { useSportCategories } from '../../hooks/queries/usePublicQueries';
import { useCreateMatch } from '../../hooks/mutations/useMatchMutations';
import { Eye, EyeOff, Trash2, Plus } from 'lucide-react';
import SubPageHeader from '../../components/common/SubPageHeader';
import MatchCard2 from '../../components/matches/MatchCard2';
import MainLayout from '../../components/layout/MainLayout';
import { useToast } from '../../context/ToastContext';
import './matches.css';

const TrophySvg = () => (
  <svg viewBox="0 0 24 24" xmlns="http://www.w3.org/2000/svg" fill="none" style={{ width: 24, height: 24 }}>
    <g id="SVGRepo_bgCarrier" strokeWidth="0"></g>
    <g id="SVGRepo_tracerCarrier" strokeLinecap="round" strokeLinejoin="round"></g>
    <g id="SVGRepo_iconCarrier">
      <path stroke="#027240" strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M11 5h10M11 9h5"></path>
      <rect width="4" height="4" x="3" y="5" stroke="#027240" strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" rx="1"></rect>
      <path stroke="#027240" strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M11 15h10m-10 4h5"></path>
      <rect width="4" height="4" x="3" y="15" stroke="#027240" strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" rx="1"></rect>
    </g>
  </svg>
);

const SKILL_LEVELS = [
  'NEWBIE',
  'YẾU',
  'TB YẾU',
  'TB',
  'TB+',
  'TB Khá',
  'Khá'
];

export default function CreateMatchPage() {
  const navigate = useNavigate();
  const createMatchMutation = useCreateMatch();
  const { toast } = useToast();

  // Queries
  const { data: bookingsData, isLoading: bookingsLoading } = useMyBookings();
  const { data: sportsData = [] } = useSportCategories();

  const bookings = Array.isArray(bookingsData) ? bookingsData : (bookingsData as any)?.data || [];

  // Helper to format booking display text concisely to prevent mobile layout overflow
  const getBookingLabel = (b: any) => {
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
    } catch (e) {
      return b.venueName || '';
    }
  };

  // Filter bookings (Only confirmed/pending status, and in the next 72h)
  const [availableBookings, setAvailableBookings] = useState<any[]>([]);
  useEffect(() => {
    const now = new Date();
    const limitTime = now.getTime() + 72 * 60 * 60 * 1000;
    const filtered = bookings.filter((b: any) => {
      const bTime = new Date(b.startTime).getTime();
      // Chấp nhận tất cả booking có trạng thái CONFIRMED hoặc PENDING trong vòng 72 giờ tới và chưa được tạo kèo đấu
      return (b.status === 'CONFIRMED' || b.status === 'PENDING') && !b.hasMatch && bTime > now.getTime() && bTime <= limitTime;
    });

    // Group bookings by venueName and formatted label to avoid duplicate venues at the same time
    const uniqueBookingsMap = new Map();
    filtered.forEach((b: any) => {
      const label = getBookingLabel(b);
      if (!uniqueBookingsMap.has(label)) {
        uniqueBookingsMap.set(label, {
          ...b,
          courtNames: [b.courtName],
          bookingIds: [b.id]
        });
      } else {
        const existing = uniqueBookingsMap.get(label);
        if (b.courtName && !existing.courtNames.includes(b.courtName)) {
          existing.courtNames.push(b.courtName);
        }
        existing.bookingIds.push(b.id);
      }
    });
    setAvailableBookings(Array.from(uniqueBookingsMap.values()));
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
  const [provinces, setProvinces] = useState<any[]>([]);
  const [districts, setDistricts] = useState<any[]>([]);
  const [selectedProvinceCode, setSelectedProvinceCode] = useState('');
  const [selectedDistrictCode, setSelectedDistrictCode] = useState('');
  const [provinceName, setProvinceName] = useState('');
  const [districtName, setDistrictName] = useState('');

  // Date & Time
  const [dateStr, setDateStr] = useState('');
  const [startTimeOption, setStartTimeOption] = useState('');
  const [endTimeOption, setEndTimeOption] = useState('');
  const [durationText, setDurationText] = useState('0 giờ');
  const [sportType, setSportType] = useState('');

  // Requirements
  const [genderPreference, setGenderPreference] = useState('ALL');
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

  // Modals
  const [showPreview, setShowPreview] = useState(false);
  const [showClearConfirm, setShowClearConfirm] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Helper for closest time block
  const getClosestTimeOption = (date: Date) => {
    const m = date.getMinutes();
    const h = date.getHours();
    if (m < 15) return `${h.toString().padStart(2, '0')}:00`;
    if (m < 45) return `${h.toString().padStart(2, '0')}:30`;
    const nextH = (h + 1) % 24;
    return `${nextH.toString().padStart(2, '0')}:00`;
  };

  // Populate time list (30-min intervals)
  const timeOptions: string[] = [];
  for (let h = 0; h < 24; h++) {
    const hStr = h.toString().padStart(2, '0');
    timeOptions.push(`${hStr}:00`);
    timeOptions.push(`${hStr}:30`);
  }

  // Initial Time Setup
  useEffect(() => {
    const date = new Date();
    const year = date.getFullYear();
    const month = (date.getMonth() + 1).toString().padStart(2, '0');
    const day = date.getDate().toString().padStart(2, '0');
    setDateStr(`${year}-${month}-${day}`);

    const closestStart = getClosestTimeOption(date);
    setStartTimeOption(closestStart);

    const nextDate = new Date(date.getTime() + 90 * 60 * 1000); // 1.5 hours later
    const closestEnd = getClosestTimeOption(nextDate);
    setEndTimeOption(closestEnd);
  }, []);

  // Fetch Provinces
  useEffect(() => {
    fetch('https://esgoo.net/api-tinhthanh/1/0.htm')
      .then(res => res.json())
      .then(d => {
        if (d.error === 0) setProvinces(d.data);
      })
      .catch(e => console.error('Fetch provinces error:', e));
  }, []);

  // Fetch Districts on Province Change
  useEffect(() => {
    if (selectedProvinceCode) {
      fetch(`https://esgoo.net/api-tinhthanh/2/${selectedProvinceCode}.htm`)
        .then(res => res.json())
        .then(d => {
          if (d.error === 0) setDistricts(d.data);
        })
        .catch(e => console.error('Fetch districts error:', e));
    } else {
      setDistricts([]);
      setSelectedDistrictCode('');
    }
  }, [selectedProvinceCode]);

  // Duration calculation
  useEffect(() => {
    if (!startTimeOption || !endTimeOption) return;
    const [sh, sm] = startTimeOption.split(':').map(Number);
    const [eh, em] = endTimeOption.split(':').map(Number);

    let diffMin = (eh * 60 + em) - (sh * 60 + sm);
    if (diffMin < 0) {
      diffMin += 24 * 60; // Next day
    }

    const hours = diffMin / 60;
    setDurationText(`${hours.toFixed(1).replace('.0', '')} giờ`);
  }, [startTimeOption, endTimeOption]);

  // Set default sport category
  useEffect(() => {
    if (sportsData.length > 0 && !sportType) {
      setSportType(sportsData[0].name);
    }
  }, [sportsData]);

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

      const payload: any = {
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
        femaleSkillNotes: femaleSkillNotes || null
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
    } catch (err: any) {
      toast.error('Lỗi tạo kèo đấu: ' + (err.response?.data?.message || err.message));
    } finally {
      setIsSubmitting(false);
    }
  };

  const selectedBooking = availableBookings.find((b: any) => b.id === selectedBookingId);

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
      : (selectedBooking?.venueAddress || ''),
    genderPreference: genderPreference,
    maleFee: Number(maleFee) || 0,
    femaleFee: Number(femaleFee) || 0,
    feeVariance: Number(feeVariance) || 0,
    maleSkillLevels: maleSkills.join(','),
    femaleSkillLevels: femaleSkills.join(','),
    currentPlayers: 1,
    maxPlayers: maxPlayers ? Number(maxPlayers) : 10,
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
                  {availableBookings.map((b: any, index: number) => (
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
                    setSelectedProvinceCode(e.target.value);
                    const opt = e.target.options[e.target.selectedIndex];
                    setProvinceName(opt.text);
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
                {sportsData.map((sport: any) => (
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

          <hr className="create-match-divider" style={{ margin: '24px 0', border: 'none', borderTop: '1px solid #e2e8f0' }} />

          {/* Section YÊU CẦU */}
          <div className="create-match-section-title" style={{ fontSize: 16 }}>
            <span>YÊU CẦU ĐỐI VỚI THÀNH VIÊN</span>
          </div>

          <div className="create-match-grid-2">
            {/* Giới tính */}
            <div className="create-match-field">
              <label className="create-match-label">
                Giới tính <span className="create-match-required">*</span>
              </label>
              <div className="gender-segmented-control">
                <button
                  type="button"
                  onClick={() => setGenderPreference('ALL')}
                  className={`gender-segment-btn ${genderPreference === 'ALL' ? 'active' : ''}`}
                >
                  Tất cả
                </button>
                <button
                  type="button"
                  onClick={() => setGenderPreference('MALE')}
                  className={`gender-segment-btn ${genderPreference === 'MALE' ? 'active' : ''}`}
                >
                  Nam
                </button>
                <button
                  type="button"
                  onClick={() => setGenderPreference('FEMALE')}
                  className={`gender-segment-btn ${genderPreference === 'FEMALE' ? 'active' : ''}`}
                >
                  Nữ
                </button>
              </div>
            </div>

            {/* Số lượng */}
            <div className="create-match-field">
              <label className="create-match-label">Số lượng thành viên tối đa</label>
              <input
                type="number"
                min={1}
                placeholder="Mặc định: 4 người chơi"
                value={maxPlayers}
                onChange={(e) => setMaxPlayers(e.target.value === '' ? '' : Number(e.target.value))}
                className="create-match-input"
              />
            </div>
          </div>

          {/* Chi phí Nam / Nữ */}
          <div className="create-match-grid-3">
            <div className="create-match-field">
              <label className="create-match-label">Chi phí Nam (VNĐ)</label>
              <div className="create-match-fee-input-group">
                <input
                  type="number"
                  min={0}
                  step={5000}
                  placeholder="Để trống nếu miễn phí"
                  value={maleFee}
                  onChange={(e) => setMaleFee(e.target.value === '' ? '' : Number(e.target.value))}
                  disabled={genderPreference === 'FEMALE'}
                  className="create-match-input"
                  style={{ flex: 1 }}
                />
                <span className="create-match-fee-symbol">đ</span>
              </div>
            </div>

            <div className="create-match-field">
              <label className="create-match-label">Chi phí Nữ (VNĐ)</label>
              <div className="create-match-fee-input-group">
                <input
                  type="number"
                  min={0}
                  step={5000}
                  placeholder="Để trống nếu miễn phí"
                  value={femaleFee}
                  onChange={(e) => setFemaleFee(e.target.value === '' ? '' : Number(e.target.value))}
                  disabled={genderPreference === 'MALE'}
                  className="create-match-input"
                  style={{ flex: 1 }}
                />
                <span className="create-match-fee-symbol">đ</span>
              </div>
            </div>

            <div className="create-match-field">
              <label className="create-match-label">Biên độ dao động (+/- VNĐ)</label>
              <div className="create-match-fee-input-group">
                <input
                  type="number"
                  min={0}
                  step={1000}
                  placeholder="Ví dụ: 5000"
                  value={feeVariance}
                  onChange={(e) => setFeeVariance(e.target.value === '' ? '' : Number(e.target.value))}
                  className="create-match-input"
                  style={{ flex: 1 }}
                />
                <span className="create-match-fee-symbol">đ</span>
              </div>
            </div>
          </div>

          {/* Trình độ */}
          <div className="create-match-grid-2">
            {/* Trình độ Nam */}
            <div className="create-match-field" style={{ opacity: genderPreference === 'FEMALE' ? 0.4 : 1 }}>
              <label className="create-match-label">Trình độ yêu cầu - Nam (Đa chọn)</label>
              <div className="skill-checkbox-grid">
                {SKILL_LEVELS.map((lvl) => (
                  <label key={`male-${lvl}`} className="skill-checkbox-item">
                    <input
                      type="checkbox"
                      checked={maleSkills.includes(lvl)}
                      disabled={genderPreference === 'FEMALE'}
                      onChange={(e) => {
                        if (e.target.checked) {
                          setMaleSkills([...maleSkills, lvl]);
                        } else {
                          setMaleSkills(maleSkills.filter((x) => x !== lvl));
                        }
                      }}
                    />
                    <span>{lvl}</span>
                  </label>
                ))}
              </div>
              <input
                type="text"
                placeholder="Ghi chú thêm về trình độ của Nam..."
                value={maleSkillNotes}
                onChange={(e) => setMaleSkillNotes(e.target.value)}
                disabled={genderPreference === 'FEMALE'}
                className="create-match-input skill-note-input"
              />
            </div>

            {/* Trình độ Nữ */}
            <div className="create-match-field" style={{ opacity: genderPreference === 'MALE' ? 0.4 : 1 }}>
              <label className="create-match-label">Trình độ yêu cầu - Nữ (Đa chọn)</label>
              <div className="skill-checkbox-grid">
                {SKILL_LEVELS.map((lvl) => (
                  <label key={`female-${lvl}`} className="skill-checkbox-item">
                    <input
                      type="checkbox"
                      checked={femaleSkills.includes(lvl)}
                      disabled={genderPreference === 'MALE'}
                      onChange={(e) => {
                        if (e.target.checked) {
                          setFemaleSkills([...femaleSkills, lvl]);
                        } else {
                          setFemaleSkills(femaleSkills.filter((x) => x !== lvl));
                        }
                      }}
                    />
                    <span>{lvl}</span>
                  </label>
                ))}
              </div>
              <input
                type="text"
                placeholder="Ghi chú thêm về trình độ của Nữ..."
                value={femaleSkillNotes}
                onChange={(e) => setFemaleSkillNotes(e.target.value)}
                disabled={genderPreference === 'MALE'}
                className="create-match-input skill-note-input"
              />
            </div>
          </div>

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

        {/* Modal: Live Preview */}
        {showPreview && (
          <div className="modal-overlay" onClick={() => setShowPreview(false)}>
            <div className="modal-content" onClick={(e) => e.stopPropagation()} style={{ maxWidth: 450 }}>
              <div className="modal-header">
                <h3 className="modal-title">XEM TRƯỚC THẺ KÈO ĐẤU</h3>
                <button className="modal-close-btn" onClick={() => setShowPreview(false)}>
                  &times;
                </button>
              </div>
              <div className="modal-body" style={{ display: 'flex', justifyContent: 'center', padding: '16px 0' }}>
                <MatchCard2
                  match={previewMatchData}
                  onJoin={() => { }}
                  onClick={() => { }}
                />
              </div>
              <div className="modal-footer">
                <button
                  type="button"
                  onClick={() => setShowPreview(false)}
                  className="modal-btn-cancel"
                  style={{ backgroundColor: '#027140', color: '#ffffff' }}
                >
                  Đóng xem trước
                </button>
              </div>
            </div>
          </div>
        )}

        {/* Modal: Clear Confirmation */}
        {showClearConfirm && (
          <div className="modal-overlay" onClick={() => setShowClearConfirm(false)}>
            <div className="modal-content" onClick={(e) => e.stopPropagation()}>
              <div className="modal-header">
                <h3 className="modal-title">Xác nhận xóa hết dữ liệu</h3>
                <button className="modal-close-btn" onClick={() => setShowClearConfirm(false)}>
                  &times;
                </button>
              </div>
              <div className="modal-body">
                <p style={{ color: '#64748b', fontSize: 15, lineHeight: 1.6 }}>
                  Bạn có chắc chắn muốn xóa toàn bộ thông tin đã nhập trong form? Hành động này không thể hoàn tác.
                </p>
              </div>
              <div className="modal-footer">
                <button
                  type="button"
                  onClick={() => setShowClearConfirm(false)}
                  className="modal-btn-cancel"
                >
                  Hủy bỏ
                </button>
                <button
                  type="button"
                  onClick={handleClearAll}
                  className="modal-btn-confirm"
                >
                  Xác nhận xóa
                </button>
              </div>
            </div>
          </div>
        )}
      </div>
    </MainLayout>
  );
}