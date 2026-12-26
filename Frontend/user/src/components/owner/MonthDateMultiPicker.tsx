import { useMemo, useState } from 'react';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import styles from './MonthDateMultiPicker.module.css';

interface MonthDateMultiPickerProps {
  selectedDates: string[]; // yyyy-MM-dd
  onChange: (dates: string[]) => void;
}

const WEEKDAY_HEADERS = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

const toIsoDate = (year: number, monthIndex: number, day: number) =>
  `${year}-${String(monthIndex + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`;

export default function MonthDateMultiPicker({
  selectedDates,
  onChange,
}: MonthDateMultiPickerProps) {
  const today = new Date();
  const [viewYear, setViewYear] = useState(today.getFullYear());
  const [viewMonth, setViewMonth] = useState(today.getMonth());

  const selectedSet = useMemo(() => new Set(selectedDates), [selectedDates]);
  const todayIso = toIsoDate(today.getFullYear(), today.getMonth(), today.getDate());

  const cells = useMemo(() => {
    const firstDayOfMonth = new Date(viewYear, viewMonth, 1);
    const daysInMonth = new Date(viewYear, viewMonth + 1, 0).getDate();
    // Monday-first offset (0=Mon .. 6=Sun)
    const leadingBlanks = (firstDayOfMonth.getDay() + 6) % 7;

    const result: (string | null)[] = [];
    for (let i = 0; i < leadingBlanks; i++) result.push(null);
    for (let d = 1; d <= daysInMonth; d++) {
      result.push(toIsoDate(viewYear, viewMonth, d));
    }
    return result;
  }, [viewYear, viewMonth]);

  const toggleDate = (iso: string) => {
    const next = new Set(selectedSet);
    if (next.has(iso)) {
      next.delete(iso);
    } else {
      next.add(iso);
    }
    onChange(Array.from(next).sort());
  };

  const handlePrevMonth = () => {
    if (viewMonth === 0) {
      setViewYear((y) => y - 1);
      setViewMonth(11);
    } else {
      setViewMonth((m) => m - 1);
    }
  };

  const handleNextMonth = () => {
    if (viewMonth === 11) {
      setViewYear((y) => y + 1);
      setViewMonth(0);
    } else {
      setViewMonth((m) => m + 1);
    }
  };

  const selectWeekdayInMonth = (weekdayOffset: number) => {
    const next = new Set(selectedSet);
    cells.forEach((iso, idx) => {
      if (iso && idx % 7 === weekdayOffset && iso >= todayIso) {
        next.add(iso);
      }
    });
    onChange(Array.from(next).sort());
  };

  return (
    <div className={styles.container}>
      <div className={styles.header}>
        <button type="button" className={styles.navBtn} onClick={handlePrevMonth} aria-label="Tháng trước">
          <ChevronLeft size={18} />
        </button>
        <div className={styles.monthTitle}>
          Tháng {viewMonth + 1} / {viewYear}
        </div>
        <button type="button" className={styles.navBtn} onClick={handleNextMonth} aria-label="Tháng sau">
          <ChevronRight size={18} />
        </button>
      </div>

      <div className={styles.weekdayRow}>
        {WEEKDAY_HEADERS.map((label, idx) => (
          <button
            key={label}
            type="button"
            className={styles.weekdayBtn}
            onClick={() => selectWeekdayInMonth(idx)}
            title={`Chọn nhanh tất cả ${label} còn lại trong tháng`}
          >
            {label}
          </button>
        ))}
      </div>

      <div className={styles.grid}>
        {cells.map((iso, idx) => {
          if (!iso) {
            return <div key={`blank-${idx}`} className={styles.blankCell} />;
          }
          const isSelected = selectedSet.has(iso);
          const isPast = iso < todayIso;
          const dayNum = Number(iso.slice(8, 10));

          return (
            <button
              key={iso}
              type="button"
              disabled={isPast}
              onClick={() => toggleDate(iso)}
              className={`${styles.dayCell} ${isSelected ? styles.dayCellSelected : ''} ${
                iso === todayIso ? styles.dayCellToday : ''
              }`}
            >
              {dayNum}
            </button>
          );
        })}
      </div>

      <div className={styles.footer}>
        <span>
          Đã chọn <strong>{selectedDates.length}</strong> ngày
        </span>
        {selectedDates.length > 0 && (
          <button type="button" className={styles.clearBtn} onClick={() => onChange([])}>
            Bỏ chọn tất cả
          </button>
        )}
      </div>
    </div>
  );
}
