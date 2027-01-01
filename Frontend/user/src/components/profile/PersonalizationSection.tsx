import { MapPin, Activity, Trophy, Calendar, Clock, Check, Edit2 } from 'lucide-react';
import { SKILL_LEVELS } from '../../constants/skillLevels';
import styles from './PersonalizationSection.module.css';

interface PersonalizationSectionProps {
  favPosition: string;
  setFavPosition: (val: string) => void;
  sportsLevel: string;
  setSportsLevel: (val: string) => void;
  experienceMonths: number | '';
  setExperienceMonths: (val: number | '') => void;
  goals: string;
  setGoals: (val: string) => void;
  frequency: string;
  setFrequency: (val: string) => void;
  trustScore: number;
  completedMatchesCount: number;
  noShowCount: number;
  isEditingPersonalization: boolean;
  setIsEditingPersonalization: (val: boolean) => void;
  handleSavePersonalization: () => Promise<void>;
}

export default function PersonalizationSection({
  favPosition,
  setFavPosition,
  sportsLevel,
  setSportsLevel,
  experienceMonths,
  setExperienceMonths,
  goals,
  setGoals,
  frequency,
  setFrequency,
  trustScore,
  completedMatchesCount,
  noShowCount,
  isEditingPersonalization,
  setIsEditingPersonalization,
  handleSavePersonalization
}: PersonalizationSectionProps) {
  return (
    <div className="overview-section-card">
      <div className="section-card-header">
        <h3 className="section-card-title">CÁ NHÂN HÓA &amp; ĐỘ UY TÍN</h3>
        <button 
          onClick={() => {
            if (isEditingPersonalization) {
              handleSavePersonalization();
            }
            setIsEditingPersonalization(!isEditingPersonalization);
          }} 
          className={`section-edit-btn ${isEditingPersonalization ? 'active' : ''}`}
          aria-label="Sửa cá nhân hóa"
        >
          {isEditingPersonalization ? <Check size={14} /> : <Edit2 size={14} />}
        </button>
      </div>

      {/* Live TrustScore & Match Stats */}
      <div className={styles.trustBanner}>
        <div className={styles.trustMetric}>
          <span className={styles.trustValue}>{Math.round(trustScore)}/100</span>
          <span className={styles.trustLabel}>Điểm uy tín</span>
        </div>
        <div className={styles.trustMetric}>
          <span className={styles.trustValue}>{completedMatchesCount}</span>
          <span className={styles.trustLabel}>Kèo hoàn thành</span>
        </div>
        <div className={styles.trustMetric}>
          <span className={`${styles.trustValue} ${noShowCount > 0 ? styles.trustValueWarn : ''}`}>
            {noShowCount}
          </span>
          <span className={styles.trustLabel}>Lần vắng mặt</span>
        </div>
      </div>

      <div className="personalization-list">
        {/* Vị trí yêu thích */}
        <div className="personal-list-item">
          <div className="item-left">
            <MapPin size={18} className="item-icon" />
            <div className="item-details">
              <span className="item-label">Vị trí yêu thích</span>
              {isEditingPersonalization ? (
                <input 
                  type="text" 
                  value={favPosition} 
                  onChange={(e) => setFavPosition(e.target.value)} 
                  className="item-input"
                />
              ) : (
                <span className="item-value">
                  {favPosition === 'Chưa cập nhật' ? (
                    <button onClick={() => setIsEditingPersonalization(true)} className="cta-link-btn">
                      + Thêm vị trí
                    </button>
                  ) : (
                    favPosition
                  )}
                </span>
              )}
            </div>
          </div>
        </div>

        {/* Trình độ (Thang 7 bậc) */}
        <div className="personal-list-item">
          <div className="item-left">
            <Activity size={18} className="item-icon" />
            <div className="item-details">
              <span className="item-label">Trình độ thể thao (Thang 7 bậc)</span>
              {isEditingPersonalization ? (
                <select
                  value={SKILL_LEVELS.includes(sportsLevel as (typeof SKILL_LEVELS)[number]) ? sportsLevel : ''}
                  onChange={(e) => setSportsLevel(e.target.value || 'Chưa cập nhật')}
                  className={styles.selectInput}
                >
                  <option value="">-- Chọn trình độ --</option>
                  {SKILL_LEVELS.map((lvl) => (
                    <option key={lvl} value={lvl}>
                      {lvl}
                    </option>
                  ))}
                </select>
              ) : (
                <span className="item-value">
                  {sportsLevel === 'Chưa cập nhật' || !sportsLevel ? (
                    <button onClick={() => setIsEditingPersonalization(true)} className="cta-link-btn">
                      + Chọn trình độ
                    </button>
                  ) : (
                    sportsLevel
                  )}
                </span>
              )}
            </div>
          </div>
        </div>

        {/* Kinh nghiệm chơi (tháng) */}
        <div className="personal-list-item">
          <div className="item-left">
            <Clock size={18} className="item-icon" />
            <div className="item-details">
              <span className="item-label">Kinh nghiệm chơi (tháng)</span>
              {isEditingPersonalization ? (
                <input
                  type="number"
                  min={0}
                  max={600}
                  placeholder="Ví dụ: 12"
                  value={experienceMonths}
                  onChange={(e) =>
                    setExperienceMonths(e.target.value === '' ? '' : Math.max(0, Number(e.target.value)))
                  }
                  className="item-input"
                />
              ) : (
                <span className="item-value">
                  {experienceMonths === '' ? (
                    <button onClick={() => setIsEditingPersonalization(true)} className="cta-link-btn">
                      + Thêm số tháng chơi
                    </button>
                  ) : (
                    `${experienceMonths} tháng`
                  )}
                </span>
              )}
            </div>
          </div>
        </div>

        {/* Mục tiêu */}
        <div className="personal-list-item">
          <div className="item-left">
            <Trophy size={18} className="item-icon" />
            <div className="item-details">
              <span className="item-label">Mục tiêu</span>
              {isEditingPersonalization ? (
                <input 
                  type="text" 
                  value={goals} 
                  onChange={(e) => setGoals(e.target.value)} 
                  className="item-input"
                />
              ) : (
                <span className="item-value">
                  {goals === 'Chưa cập nhật' ? (
                    <button onClick={() => setIsEditingPersonalization(true)} className="cta-link-btn">
                      + Thêm mục tiêu
                    </button>
                  ) : (
                    goals
                  )}
                </span>
              )}
            </div>
          </div>
        </div>

        {/* Tần suất chơi */}
        <div className="personal-list-item no-border">
          <div className="item-left">
            <Calendar size={18} className="item-icon" />
            <div className="item-details">
              <span className="item-label">Tần suất chơi</span>
              {isEditingPersonalization ? (
                <input 
                  type="text" 
                  value={frequency} 
                  onChange={(e) => setFrequency(e.target.value)} 
                  className="item-input"
                />
              ) : (
                <div className="frequency-display-row">
                  <span className="item-value">
                    {frequency === 'Chưa cập nhật' ? (
                      <button onClick={() => setIsEditingPersonalization(true)} className="cta-link-btn">
                        + Thiết lập tần suất
                      </button>
                    ) : (
                      frequency
                    )}
                  </span>
                  
                  <div className={`frequency-mini-calendar2 ${frequency === 'Chưa cập nhật' ? 'not-configured' : ''}`}>
                    {['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'].map((day) => {
                      const isActive = frequency !== 'Chưa cập nhật' && ['T2', 'T4', 'T6'].includes(day);
                      return (
                        <span key={day} className={`mini-day2 ${isActive ? 'active' : ''}`}>
                          {day}
                        </span>
                      );
                    })}
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
