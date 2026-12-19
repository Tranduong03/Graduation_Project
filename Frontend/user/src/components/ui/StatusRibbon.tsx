import type { CSSProperties, ReactNode } from 'react';
import styles from './StatusRibbon.module.css';

export type StatusRibbonVariant = 'daily' | 'fixed' | 'paid' | 'unpaid' | 'cancelled';

interface StatusRibbonProps {
  variant: StatusRibbonVariant;
  children: ReactNode;
  className?: string;
  style?: CSSProperties;
}

export default function StatusRibbon({
  variant,
  children,
  className,
  style,
}: StatusRibbonProps) {
  if (variant === 'daily' || variant === 'fixed') {
    const ribbonClass = `${styles.primaryRibbon} ${variant === 'fixed' ? styles.fixed : styles.daily}`;
    return (
      <div className={`${styles.wrapper} ${className ?? ''}`.trim()} style={style}>
        <div className={ribbonClass}>{children}</div>
      </div>
    );
  }

  if (variant === 'paid' || variant === 'unpaid') {
    const badgeClass = `${styles.secondaryRibbon} ${variant === 'paid' ? styles.paid : styles.unpaid} ${className ?? ''}`.trim();
    return (
      <div className={badgeClass} style={style}>
        {children}
      </div>
    );
  }

  return (
    <div className={`${styles.badgeAlert} ${className ?? ''}`.trim()} style={style}>
      {children}
    </div>
  );
}
