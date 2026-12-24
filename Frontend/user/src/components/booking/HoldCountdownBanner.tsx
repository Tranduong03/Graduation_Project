import { useEffect, useRef, useState } from 'react';
import styles from './HoldCountdownBanner.module.css';

interface HoldCountdownBannerProps {
  expiresAtIso: string;
  totalSeconds?: number;
  onExpire?: () => void;
  label?: string;
}

function calcRemainingSeconds(expiresAtIso: string): number {
  const diffMs = new Date(expiresAtIso).getTime() - Date.now();
  return Math.max(0, Math.ceil(diffMs / 1000));
}

export default function HoldCountdownBanner({
  expiresAtIso,
  totalSeconds = 180,
  onExpire,
  label = 'Đơn của bạn còn được giữ chỗ trong',
}: HoldCountdownBannerProps) {
  const [remaining, setRemaining] = useState<number>(() => calcRemainingSeconds(expiresAtIso));
  const expiredTriggeredRef = useRef(false);
  const onExpireRef = useRef(onExpire);
  onExpireRef.current = onExpire;

  useEffect(() => {
    expiredTriggeredRef.current = false;
    const initial = calcRemainingSeconds(expiresAtIso);
    setRemaining(initial);

    if (initial <= 0) {
      expiredTriggeredRef.current = true;
      onExpireRef.current?.();
      return;
    }

    const timer = window.setInterval(() => {
      const next = calcRemainingSeconds(expiresAtIso);
      setRemaining(next);
      if (next <= 0 && !expiredTriggeredRef.current) {
        expiredTriggeredRef.current = true;
        window.clearInterval(timer);
        onExpireRef.current?.();
      }
    }, 1000);

    return () => window.clearInterval(timer);
  }, [expiresAtIso]);

  const safeTotal = Math.max(1, totalSeconds);
  const ratio = Math.min(1, Math.max(0, remaining / safeTotal));
  const percent = Math.round(ratio * 1000) / 10;

  const urgencyClass =
    ratio > 0.5
      ? styles.stateSafe
      : ratio > 0.2
        ? styles.stateWarning
        : styles.stateDanger;

  const minutes = Math.floor(remaining / 60);
  const seconds = remaining % 60;
  const formatted = `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;

  return (
    <div className={`${styles.banner} ${urgencyClass}`} role="status" aria-live="polite">
      <div className={styles.content}>
        <p className={styles.label}>{label}</p>
        <div className={styles.timer}>{formatted}</div>
      </div>
      <div className={styles.progressTrack} aria-hidden="true">
        <div
          className={styles.progressFill}
          style={{ width: `${percent}%` }}
        />
      </div>
    </div>
  );
}
