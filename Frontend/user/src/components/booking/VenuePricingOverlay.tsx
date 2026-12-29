import { ChevronLeft } from 'lucide-react';
import PricingTable, { type PriceRuleItem } from '../ui/PricingTable';
import styles from './VenuePricingOverlay.module.css';

interface VenuePricingSource {
  name?: string;
  sportTypes?: string[];
  operatingStartHour?: string;
  operatingEndHour?: string;
  priceRules?: PriceRuleItem[];
}

interface VenuePricingOverlayProps {
  venue?: VenuePricingSource | null;
  isLoading?: boolean;
  onClose: () => void;
}

export default function VenuePricingOverlay({
  venue,
  isLoading = false,
  onClose,
}: VenuePricingOverlayProps) {
  return (
    <div className={styles.overlay} role="dialog" aria-modal="true" aria-label="Xem sân và bảng giá">
      <header className={styles.header}>
        <button
          type="button"
          className={styles.backBtn}
          onClick={onClose}
          aria-label="Quay lại đặt lịch"
        >
          <ChevronLeft size={24} aria-hidden="true" />
        </button>
        <h1 className={styles.headerTitle}>Xem sân và bảng giá</h1>
        <div className={styles.headerSpacer} />
      </header>

      <div className={styles.body}>
        {isLoading ? (
          <div className={styles.loadingText}>Đang tải bảng giá sân...</div>
        ) : (
          <PricingTable
            variant="overlay"
            priceRules={venue?.priceRules || []}
            sportTypes={venue?.sportTypes || []}
            operatingStartHour={venue?.operatingStartHour}
            operatingEndHour={venue?.operatingEndHour}
          />
        )}
      </div>
    </div>
  );
}
