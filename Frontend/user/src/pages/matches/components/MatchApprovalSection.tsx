import type { MatchApprovalCriteriaDto, MatchApprovalMode } from '../../../types/match';
import styles from './MatchApprovalSection.module.css';

interface MatchApprovalSectionProps {
  showPlayerCount: boolean;
  setShowPlayerCount: (val: boolean) => void;
  approvalMode: MatchApprovalMode;
  setApprovalMode: (val: MatchApprovalMode) => void;
  criteria: MatchApprovalCriteriaDto;
  setCriteria: (val: MatchApprovalCriteriaDto) => void;
}

export default function MatchApprovalSection({
  showPlayerCount,
  setShowPlayerCount,
  approvalMode,
  setApprovalMode,
  criteria,
  setCriteria,
}: MatchApprovalSectionProps) {
  const hasMinExperience = criteria.minExperienceMonths !== null && criteria.minExperienceMonths !== undefined;
  const hasMinTrustScore = criteria.minTrustScore !== null && criteria.minTrustScore !== undefined;
  const hasMinCompletedMatches = criteria.minCompletedMatches !== null && criteria.minCompletedMatches !== undefined;

  return (
    <div className={styles.section}>
      <div className="create-match-section-title">
        <span>HIỂN THỊ &amp; QUY TẮC DUYỆT THÀNH VIÊN</span>
      </div>

      {/* Show / Hide player count toggle */}
      <div className={styles.visibilityCard}>
        <div className={styles.visibilityInfo}>
          <span className={styles.visibilityTitle}>Công khai số lượng người chơi (VD: 10/16)</span>
          <span className={styles.visibilityDesc}>
            {showPlayerCount
              ? 'Người xem sẽ thấy rõ sĩ số hiện tại và danh sách thành viên đã tham gia.'
              : 'Đang ẩn sĩ số: người xem chỉ thấy trạng thái "Còn chỗ" hoặc "Đã đủ chỗ", không xem được danh sách thành viên.'}
          </span>
        </div>
        <label className={styles.switchLabel}>
          <input
            type="checkbox"
            checked={showPlayerCount}
            onChange={(e) => setShowPlayerCount(e.target.checked)}
            className={styles.switchInput}
          />
          <span>{showPlayerCount ? 'Công khai' : 'Đang ẩn'}</span>
        </label>
      </div>

      {/* Approval mode selector */}
      <div className={styles.modeGrid}>
        <button
          type="button"
          className={`${styles.modeCard} ${approvalMode === 'MANUAL' ? styles.modeCardActive : ''}`}
          onClick={() => setApprovalMode('MANUAL')}
        >
          <span className={styles.modeCardHeader}>
            <input type="radio" readOnly checked={approvalMode === 'MANUAL'} />
            <span>Duyệt tay</span>
          </span>
          <span className={styles.modeCardDesc}>
            Mọi yêu cầu tham gia sẽ ở trạng thái chờ để Host chủ động xem và duyệt.
          </span>
        </button>

        <button
          type="button"
          className={`${styles.modeCard} ${approvalMode === 'AUTO_ALL' ? styles.modeCardActive : ''}`}
          onClick={() => setApprovalMode('AUTO_ALL')}
        >
          <span className={styles.modeCardHeader}>
            <input type="radio" readOnly checked={approvalMode === 'AUTO_ALL'} />
            <span>Tự duyệt tất cả</span>
          </span>
          <span className={styles.modeCardDesc}>
            Tự động duyệt ngay mọi người chơi đăng ký cho đến khi kèo đủ chỗ.
          </span>
        </button>

        <button
          type="button"
          className={`${styles.modeCard} ${approvalMode === 'AUTO_CRITERIA' ? styles.modeCardActive : ''}`}
          onClick={() => setApprovalMode('AUTO_CRITERIA')}
        >
          <span className={styles.modeCardHeader}>
            <input type="radio" readOnly checked={approvalMode === 'AUTO_CRITERIA'} />
            <span>Tự duyệt theo tiêu chí</span>
          </span>
          <span className={styles.modeCardDesc}>
            Chỉ tự động duyệt khi hồ sơ người chơi đạt đủ các tiêu chí được tick bên dưới.
          </span>
        </button>
      </div>

      {/* Criteria checklist */}
      {approvalMode === 'AUTO_CRITERIA' && (
        <div className={styles.criteriaBox}>
          <h4 className={styles.criteriaTitle}>Bảng tiêu chí duyệt tự động</h4>
          <div className={styles.criteriaList}>
            {/* Skill level */}
            <div className={styles.criteriaRow}>
              <label className={styles.criteriaCheckLabel}>
                <input
                  type="checkbox"
                  checked={criteria.requireSkillMatch}
                  onChange={(e) =>
                    setCriteria({ ...criteria, requireSkillMatch: e.target.checked })
                  }
                  className={styles.criteriaCheckInput}
                />
                <span>Khớp trình độ yêu cầu (thang 7 bậc theo giới tính đã chọn ở trên)</span>
              </label>
            </div>

            {/* Experience months */}
            <div className={styles.criteriaRow}>
              <label className={styles.criteriaCheckLabel}>
                <input
                  type="checkbox"
                  checked={hasMinExperience}
                  onChange={(e) =>
                    setCriteria({
                      ...criteria,
                      minExperienceMonths: e.target.checked ? 6 : null,
                    })
                  }
                  className={styles.criteriaCheckInput}
                />
                <span>Kinh nghiệm chơi tối thiểu</span>
              </label>
              <div className={styles.criteriaNumberGroup}>
                <input
                  type="number"
                  min={1}
                  max={240}
                  disabled={!hasMinExperience}
                  value={criteria.minExperienceMonths ?? ''}
                  onChange={(e) =>
                    setCriteria({
                      ...criteria,
                      minExperienceMonths: e.target.value === '' ? null : Math.max(1, Number(e.target.value)),
                    })
                  }
                  className={styles.criteriaNumberInput}
                />
                <span className={styles.criteriaUnit}>tháng</span>
              </div>
            </div>

            {/* Trust score */}
            <div className={styles.criteriaRow}>
              <label className={styles.criteriaCheckLabel}>
                <input
                  type="checkbox"
                  checked={hasMinTrustScore}
                  onChange={(e) =>
                    setCriteria({
                      ...criteria,
                      minTrustScore: e.target.checked ? 85 : null,
                    })
                  }
                  className={styles.criteriaCheckInput}
                />
                <span>Điểm uy tín TrustScore tối thiểu</span>
              </label>
              <div className={styles.criteriaNumberGroup}>
                <input
                  type="number"
                  min={0}
                  max={100}
                  disabled={!hasMinTrustScore}
                  value={criteria.minTrustScore ?? ''}
                  onChange={(e) =>
                    setCriteria({
                      ...criteria,
                      minTrustScore:
                        e.target.value === ''
                          ? null
                          : Math.min(100, Math.max(0, Number(e.target.value))),
                    })
                  }
                  className={styles.criteriaNumberInput}
                />
                <span className={styles.criteriaUnit}>/ 100 điểm</span>
              </div>
            </div>

            {/* Completed matches */}
            <div className={styles.criteriaRow}>
              <label className={styles.criteriaCheckLabel}>
                <input
                  type="checkbox"
                  checked={hasMinCompletedMatches}
                  onChange={(e) =>
                    setCriteria({
                      ...criteria,
                      minCompletedMatches: e.target.checked ? 3 : null,
                    })
                  }
                  className={styles.criteriaCheckInput}
                />
                <span>Số kèo đã hoàn thành tối thiểu</span>
              </label>
              <div className={styles.criteriaNumberGroup}>
                <input
                  type="number"
                  min={1}
                  max={500}
                  disabled={!hasMinCompletedMatches}
                  value={criteria.minCompletedMatches ?? ''}
                  onChange={(e) =>
                    setCriteria({
                      ...criteria,
                      minCompletedMatches: e.target.value === '' ? null : Math.max(1, Number(e.target.value)),
                    })
                  }
                  className={styles.criteriaNumberInput}
                />
                <span className={styles.criteriaUnit}>kèo</span>
              </div>
            </div>

            {/* Gender match */}
            <div className={styles.criteriaRow}>
              <label className={styles.criteriaCheckLabel}>
                <input
                  type="checkbox"
                  checked={criteria.requireGenderMatch}
                  onChange={(e) =>
                    setCriteria({ ...criteria, requireGenderMatch: e.target.checked })
                  }
                  className={styles.criteriaCheckInput}
                />
                <span>Khớp giới tính yêu cầu của kèo</span>
              </label>
            </div>
          </div>

          <div className={styles.fallbackSection}>
            <span className={styles.fallbackLabel}>Nếu người chơi chưa đạt đủ tiêu chí:</span>
            <div className={styles.fallbackOptions}>
              <label className={styles.fallbackOption}>
                <input
                  type="radio"
                  name="criteriaFallback"
                  checked={criteria.fallbackToManual}
                  onChange={() => setCriteria({ ...criteria, fallbackToManual: true })}
                />
                <span>Chuyển sang chờ Host duyệt tay (Khuyên dùng)</span>
              </label>
              <label className={styles.fallbackOption}>
                <input
                  type="radio"
                  name="criteriaFallback"
                  checked={!criteria.fallbackToManual}
                  onChange={() => setCriteria({ ...criteria, fallbackToManual: false })}
                />
                <span>Từ chối tự động ngay</span>
              </label>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
