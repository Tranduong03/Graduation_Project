const SKILL_LEVELS = [
  'NEWBIE',
  'YẾU',
  'TB YẾU',
  'TB',
  'TB+',
  'TB Khá',
  'Khá',
] as const;

export function TrophySvg() {
  return (
    <svg viewBox="0 0 24 24" xmlns="http://www.w3.org/2000/svg" fill="none" width={24} height={24}>
      <path
        stroke="#027240"
        strokeLinecap="round"
        strokeLinejoin="round"
        strokeWidth="2"
        d="M11 5h10M11 9h5"
      />
      <rect
        width="4"
        height="4"
        x="3"
        y="5"
        stroke="#027240"
        strokeLinecap="round"
        strokeLinejoin="round"
        strokeWidth="2"
        rx="1"
      />
      <path
        stroke="#027240"
        strokeLinecap="round"
        strokeLinejoin="round"
        strokeWidth="2"
        d="M11 15h10m-10 4h5"
      />
      <rect
        width="4"
        height="4"
        x="3"
        y="15"
        stroke="#027240"
        strokeLinecap="round"
        strokeLinejoin="round"
        strokeWidth="2"
        rx="1"
      />
    </svg>
  );
}

interface MatchRequirementsSectionProps {
  genderPreference: 'ALL' | 'MALE' | 'FEMALE';
  setGenderPreference: (val: 'ALL' | 'MALE' | 'FEMALE') => void;
  maxPlayers: number | '';
  setMaxPlayers: (val: number | '') => void;
  maleFee: number | '';
  setMaleFee: (val: number | '') => void;
  femaleFee: number | '';
  setFemaleFee: (val: number | '') => void;
  feeVariance: number | '';
  setFeeVariance: (val: number | '') => void;
  maleSkills: string[];
  setMaleSkills: (val: string[]) => void;
  femaleSkills: string[];
  setFemaleSkills: (val: string[]) => void;
  maleSkillNotes: string;
  setMaleSkillNotes: (val: string) => void;
  femaleSkillNotes: string;
  setFemaleSkillNotes: (val: string) => void;
}

export default function MatchRequirementsSection({
  genderPreference,
  setGenderPreference,
  maxPlayers,
  setMaxPlayers,
  maleFee,
  setMaleFee,
  femaleFee,
  setFemaleFee,
  feeVariance,
  setFeeVariance,
  maleSkills,
  setMaleSkills,
  femaleSkills,
  setFemaleSkills,
  maleSkillNotes,
  setMaleSkillNotes,
  femaleSkillNotes,
  setFemaleSkillNotes,
}: MatchRequirementsSectionProps) {
  return (
    <>
      <div className="create-match-section-title">
        <span>YÊU CẦU ĐỐI VỚI THÀNH VIÊN</span>
      </div>

      <div className="create-match-grid-2">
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
            />
            <span className="create-match-fee-symbol">đ</span>
          </div>
        </div>
      </div>

      <div className="create-match-grid-2">
        <div
          className="create-match-field"
          style={{ opacity: genderPreference === 'FEMALE' ? 0.4 : 1 }}
        >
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

        <div
          className="create-match-field"
          style={{ opacity: genderPreference === 'MALE' ? 0.4 : 1 }}
        >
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
    </>
  );
}
