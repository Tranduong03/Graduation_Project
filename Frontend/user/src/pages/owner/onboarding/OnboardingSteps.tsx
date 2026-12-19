import { useEffect, useState } from 'react';
import {
  CheckCircle2,
  ChevronRight,
  Loader2,
  TrendingUp,
  Trophy,
  Users,
  Wifi,
} from 'lucide-react';
import { useSportCategories } from '../../../hooks/queries/usePublicQueries';
import { FALLBACK_SPORTS } from '../../../utils/sport';
import styles from './OwnerOnboarding.module.css';

export interface OnboardingDraftFormData {
  sportTypes?: string[];
  venueName?: string;
  provinceCode?: string;
  districtCode?: string;
  wardCode?: string;
  street?: string;
  venueAddress?: string;
  contactPhone?: string;
  description?: string;
  operatingStartHour?: string;
  operatingEndHour?: string;
  venueScale?: number;
}

interface AdminDivisionItem {
  id: string;
  full_name: string;
}

interface EsgooResponse {
  error: number;
  data: AdminDivisionItem[];
}

export function ProgressBar({ step, total }: { step: number; total: number }) {
  const pct = Math.round((step / total) * 100);
  return (
    <div className={styles.progressTrack}>
      <div className={styles.progressFill} style={{ width: `${pct}%` }} />
    </div>
  );
}

export function Step1({ onNext }: { onNext: () => void }) {
  const benefits = [
    { icon: <TrendingUp size={20} color="#f59e0b" />, text: 'Theo dõi lịch đặt & doanh thu theo thời gian thực' },
    { icon: <Wifi size={20} color="#34d399" />, text: 'Cho thuê sân trực tuyến 24/7, không cần gọi điện' },
    { icon: <Users size={20} color="#60a5fa" />, text: 'Tiếp cận hàng nghìn người chơi trong khu vực' },
    { icon: <Trophy size={20} color="#c084fc" />, text: 'Quản lý nhiều sân & chi nhánh trên một nền tảng' },
  ];

  return (
    <div>
      <div className={styles.heroCenter}>
        <div className={styles.heroIconBox}>
          <Trophy size={36} color="#f59e0b" />
        </div>
        <h2 className={styles.heroTitle}>Trở thành Chủ sân</h2>
        <p className={styles.heroSub}>Mở rộng kinh doanh, tăng thu nhập với SportConnect</p>
      </div>
      <div className={styles.benefitList}>
        {benefits.map((b, i) => (
          <div key={i} className={`${styles.card} ${styles.benefitCard}`}>
            <div className={styles.benefitIcon}>{b.icon}</div>
            <span className={styles.benefitText}>{b.text}</span>
          </div>
        ))}
      </div>
      <button type="button" className={styles.btnPrimary} onClick={onNext}>
        Bắt đầu đăng ký <ChevronRight size={18} />
      </button>
    </div>
  );
}

export function Step2({
  data,
  onNext,
}: {
  data: OnboardingDraftFormData;
  onNext: (d: Partial<OnboardingDraftFormData>) => void;
}) {
  const [selected, setSelected] = useState<string[]>(data.sportTypes || []);
  const { data: sportsData = [] } = useSportCategories();

  const sports = sportsData.length > 0 ? sportsData : FALLBACK_SPORTS;
  const toggle = (s: string) =>
    setSelected((prev) => (prev.includes(s) ? prev.filter((x) => x !== s) : [...prev, s]));

  return (
    <div>
      <h2 className={styles.stepTitle}>Loại sân thể thao</h2>
      <p className={styles.stepSubtitle}>Chọn một hoặc nhiều loại sân bạn đang kinh doanh</p>
      <div className={styles.sportsGrid}>
        {sports.map((sport) => {
          const active = selected.includes(sport.name);
          return (
            <button
              type="button"
              key={sport.name}
              onClick={() => toggle(sport.name)}
              className={`${styles.sportBtn} ${active ? styles.sportBtnActive : ''}`}
            >
              <div className={styles.sportIcon}>{sport.icon}</div>
              {sport.name}
              {active && <CheckCircle2 size={14} className={styles.sportCheckIcon} />}
            </button>
          );
        })}
      </div>
      <button
        type="button"
        className={`${styles.btnPrimary} ${selected.length === 0 ? styles.btnDisabled : ''}`}
        disabled={selected.length === 0}
        onClick={() => onNext({ sportTypes: selected })}
      >
        Tiếp tục <ChevronRight size={18} />
      </button>
    </div>
  );
}

export function Step3({
  data,
  onNext,
}: {
  data: OnboardingDraftFormData;
  onNext: (d: Partial<OnboardingDraftFormData>) => void;
}) {
  const [venueName, setVenueName] = useState(data.venueName || '');
  const [provinces, setProvinces] = useState<AdminDivisionItem[]>([]);
  const [districts, setDistricts] = useState<AdminDivisionItem[]>([]);
  const [wards, setWards] = useState<AdminDivisionItem[]>([]);

  const [provinceCode, setProvinceCode] = useState(data.provinceCode || '');
  const [districtCode, setDistrictCode] = useState(data.districtCode || '');
  const [wardCode, setWardCode] = useState(data.wardCode || '');
  const [street, setStreet] = useState(data.street || '');

  const [contactPhone, setContactPhone] = useState(data.contactPhone || '');
  const [description, setDescription] = useState(data.description || '');
  const [operatingStartHour, setOperatingStartHour] = useState(data.operatingStartHour || '06:00');
  const [operatingEndHour, setOperatingEndHour] = useState(data.operatingEndHour || '22:00');

  useEffect(() => {
    fetch('https://esgoo.net/api-tinhthanh/1/0.htm')
      .then((res) => res.json() as Promise<EsgooResponse>)
      .then((d) => {
        if (d.error === 0) setProvinces(d.data);
      })
      .catch((e) => console.error(e));
  }, []);

  useEffect(() => {
    if (!provinceCode) {
      return;
    }
    let cancelled = false;
    fetch(`https://esgoo.net/api-tinhthanh/2/${provinceCode}.htm`)
      .then((res) => res.json() as Promise<EsgooResponse>)
      .then((d) => {
        if (!cancelled && d.error === 0) {
          setDistricts(d.data);
          setDistrictCode((prev) => (d.data.some((x) => x.id === prev) ? prev : ''));
        }
      })
      .catch((e) => console.error(e));
    return () => {
      cancelled = true;
    };
  }, [provinceCode]);

  useEffect(() => {
    if (!districtCode) {
      return;
    }
    let cancelled = false;
    fetch(`https://esgoo.net/api-tinhthanh/3/${districtCode}.htm`)
      .then((res) => res.json() as Promise<EsgooResponse>)
      .then((d) => {
        if (!cancelled && d.error === 0) {
          setWards(d.data);
          setWardCode((prev) => (d.data.some((x) => x.id === prev) ? prev : ''));
        }
      })
      .catch((e) => console.error(e));
    return () => {
      cancelled = true;
    };
  }, [districtCode]);

  const activeDistricts = provinceCode ? districts : [];
  const activeWards = provinceCode && districtCode ? wards : [];

  const isValid = Boolean(
    venueName.trim() && provinceCode && districtCode && wardCode && street.trim() && contactPhone.trim()
  );

  const handleNext = () => {
    const provinceName = provinces.find((x) => x.id === provinceCode)?.full_name || '';
    const districtName = activeDistricts.find((x) => x.id === districtCode)?.full_name || '';
    const wardName = activeWards.find((x) => x.id === wardCode)?.full_name || '';
    const venueAddress = `${street.trim()}, ${wardName}, ${districtName}, ${provinceName}`;

    onNext({
      venueName,
      provinceCode,
      districtCode,
      wardCode,
      street,
      venueAddress,
      contactPhone,
      description,
      operatingStartHour,
      operatingEndHour,
    });
  };

  return (
    <div className={styles.formCol}>
      <div>
        <h2 className={styles.stepTitle}>Thông tin cơ bản</h2>
        <p className={styles.stepSubtitle}>Điền thông tin sân của bạn</p>
      </div>
      <div>
        <label className={styles.label}>Tên sân *</label>
        <input
          placeholder="VD: Sân Cầu Lông Thành Công"
          value={venueName}
          onChange={(e) => setVenueName(e.target.value)}
          className={styles.input}
        />
      </div>

      <div className={styles.addressBox}>
        <label className={`${styles.label} ${styles.addressLabel}`}>Địa chỉ khu vực *</label>

        <select
          value={provinceCode}
          onChange={(e) => {
            setProvinceCode(e.target.value);
            setDistrictCode('');
            setWardCode('');
          }}
          className={`${styles.input} ${styles.select}`}
        >
          <option value="" disabled>
            -- Chọn Tỉnh / Thành phố --
          </option>
          {provinces.map((p) => (
            <option key={p.id} value={p.id}>
              {p.full_name}
            </option>
          ))}
        </select>

        <div className={styles.flexRow12}>
          <select
            value={districtCode}
            onChange={(e) => {
              setDistrictCode(e.target.value);
              setWardCode('');
            }}
            className={`${styles.input} ${styles.select} ${styles.flex1}`}
            disabled={!provinceCode}
          >
            <option value="" disabled>
              -- Quận / Huyện --
            </option>
            {activeDistricts.map((d) => (
              <option key={d.id} value={d.id}>
                {d.full_name}
              </option>
            ))}
          </select>
          <select
            value={wardCode}
            onChange={(e) => setWardCode(e.target.value)}
            className={`${styles.input} ${styles.select} ${styles.flex1}`}
            disabled={!districtCode}
          >
            <option value="" disabled>
              -- Phường / Xã --
            </option>
            {activeWards.map((w) => (
              <option key={w.id} value={w.id}>
                {w.full_name}
              </option>
            ))}
          </select>
        </div>

        <input
          placeholder="Số nhà, Tên đường, Tòa nhà..."
          value={street}
          onChange={(e) => setStreet(e.target.value)}
          className={styles.input}
        />
      </div>

      <div>
        <label className={styles.label}>Số điện thoại liên hệ *</label>
        <input
          placeholder="0901 234 567"
          value={contactPhone}
          onChange={(e) => setContactPhone(e.target.value)}
          className={styles.input}
          type="tel"
        />
      </div>
      <div>
        <label className={styles.label}>Mô tả ngắn (không bắt buộc)</label>
        <textarea
          placeholder="Giới thiệu ngắn về sân của bạn..."
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          rows={3}
          className={`${styles.input} ${styles.textarea}`}
        />
      </div>
      <div className={styles.flexRow12}>
        <div className={styles.flex1}>
          <label className={styles.label}>Giờ mở cửa</label>
          <input
            type="time"
            value={operatingStartHour}
            onChange={(e) => setOperatingStartHour(e.target.value)}
            className={styles.input}
          />
        </div>
        <div className={styles.flex1}>
          <label className={styles.label}>Giờ đóng cửa</label>
          <input
            type="time"
            value={operatingEndHour}
            onChange={(e) => setOperatingEndHour(e.target.value)}
            className={styles.input}
          />
        </div>
      </div>
      <button
        type="button"
        className={`${styles.btnPrimary} ${!isValid ? styles.btnDisabled : ''}`}
        disabled={!isValid}
        onClick={handleNext}
      >
        Tiếp tục <ChevronRight size={18} />
      </button>
    </div>
  );
}

export function Step4({
  data,
  onNext,
}: {
  data: OnboardingDraftFormData;
  onNext: (d: Partial<OnboardingDraftFormData>) => void;
}) {
  const [scale, setScale] = useState<number>(data.venueScale || 1);
  const presets = [1, 2, 3, 4, 5, 6, 8, 10];
  return (
    <div>
      <h2 className={styles.stepTitle}>Quy mô sân</h2>
      <p className={styles.stepSubtitle}>Tổng số sân/court bạn đang vận hành</p>
      <div className={styles.scaleHero}>
        <div className={styles.scaleNumber}>{scale}</div>
        <div className={styles.scaleUnit}>sân / court</div>
      </div>
      <div className={styles.presetRow}>
        {presets.map((p) => (
          <button
            type="button"
            key={p}
            onClick={() => setScale(p)}
            className={`${styles.presetChip} ${scale === p ? styles.presetChipActive : ''}`}
          >
            {p}
          </button>
        ))}
      </div>
      <div>
        <label className={styles.scaleCustomLabel}>Hoặc nhập số chính xác:</label>
        <input
          type="number"
          min={1}
          max={999}
          value={scale}
          onChange={(e) => setScale(Math.max(1, Number(e.target.value)))}
          className={`${styles.input} ${styles.scaleInput}`}
        />
      </div>
      <button
        type="button"
        className={styles.btnPrimary}
        onClick={() => onNext({ venueScale: scale })}
      >
        Tiếp tục <ChevronRight size={18} />
      </button>
    </div>
  );
}

export function Step6({
  data,
  onSubmit,
}: {
  data: OnboardingDraftFormData;
  onSubmit: () => Promise<void>;
}) {
  const [submitting, setSubmitting] = useState(false);
  const rows: [string, string | number | undefined][] = [
    ['Loại sân', data.sportTypes?.join(', ')],
    ['Tên sân', data.venueName],
    ['Địa chỉ', data.venueAddress],
    ['Liên hệ', data.contactPhone],
    ['Mô tả', data.description || '—'],
    ['Giờ hoạt động', `${data.operatingStartHour || '06:00'} – ${data.operatingEndHour || '22:00'}`],
    ['Số lượng sân', data.venueScale],
  ];

  const handleSubmit = async () => {
    setSubmitting(true);
    await onSubmit();
    setSubmitting(false);
  };

  return (
    <div>
      <h2 className={styles.stepTitle}>Xác nhận thông tin</h2>
      <p className={styles.stepSubtitle}>Kiểm tra lại trước khi gửi yêu cầu</p>
      <div className={`${styles.card} ${styles.summaryList}`}>
        {rows.map(([k, v]) => (
          <div key={k} className={styles.summaryRow}>
            <span className={styles.summaryKey}>{k}</span>
            <span className={styles.summaryVal}>{v ?? '—'}</span>
          </div>
        ))}
      </div>
      <button
        type="button"
        className={`${styles.btnPrimary} ${submitting ? styles.btnDisabled : styles.btnSubmit}`}
        onClick={handleSubmit}
        disabled={submitting}
      >
        {submitting ? <Loader2 size={18} className="animate-spin" /> : <CheckCircle2 size={18} />}
        {submitting ? 'Đang gửi...' : 'Gửi yêu cầu đăng ký'}
      </button>
    </div>
  );
}
