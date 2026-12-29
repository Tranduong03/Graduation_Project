import { formatOperatingHour } from '../../utils/time';
import './PricingTable.css';

export interface PriceRuleItem {
  dayOfWeek: number | null;
  startHour: string;
  endHour: string;
  price: number;
  description?: string | null;
  sportType?: string;
}

interface PricingTableProps {
  priceRules: PriceRuleItem[];
  sportTypes?: string[];
  isDark?: boolean;
  variant?: 'default' | 'overlay';
  operatingStartHour?: string;
  operatingEndHour?: string;
}

interface GroupedPriceRow {
  daysText: string;
  daysOrder: number;
  timeSlot: string;
  fixedPrice: number | null;
  casualPrice: number | null;
  isFirstOfGroup: boolean;
  rowSpan: number;
}

function buildRowsForRules(
  rules: PriceRuleItem[],
  operatingStartHour?: string,
  operatingEndHour?: string,
): GroupedPriceRow[] {
  const normalizeTime = (t: string) => (t ? t.substring(0, 5) : '');

  const groups: Record<
    string,
    {
      dayGroup: string;
      daysOrder: number;
      startHour: string;
      endHour: string;
      fixedPrice: number | null;
      casualPrice: number | null;
      defaultPrice: number | null;
    }
  > = {};

  rules.forEach((rule) => {
    let start = normalizeTime(rule.startHour);
    let end = normalizeTime(rule.endHour);

    if (start === '00:00' && (end === '23:59' || end === '24:00' || end === '23:59:59')) {
      if (operatingStartHour) start = normalizeTime(operatingStartHour);
      if (operatingEndHour) end = normalizeTime(operatingEndHour);
    }

    const day = rule.dayOfWeek;
    let dayGroupKey = 'all';
    let dayGroupText = 'T2 - CN';
    let daysOrder = 3;

    if (day !== null && day !== undefined) {
      if (day >= 1 && day <= 5) {
        dayGroupKey = 'weekday';
        dayGroupText = 'T2 - T6';
        daysOrder = 1;
      } else if (day === 6 || day === 0) {
        dayGroupKey = 'weekend';
        dayGroupText = 'T7 - CN';
        daysOrder = 2;
      } else {
        dayGroupKey = `day-${day}`;
        dayGroupText = day === 0 ? 'CN' : `Thứ ${day + 1}`;
        daysOrder = day === 0 ? 2.5 : day + 0.1;
      }
    }

    const key = `${dayGroupKey}_${start}_${end}`;
    if (!groups[key]) {
      groups[key] = {
        dayGroup: dayGroupText,
        daysOrder,
        startHour: start,
        endHour: end,
        fixedPrice: null,
        casualPrice: null,
        defaultPrice: null,
      };
    }

    const desc = (rule.description || '').toLowerCase();
    const isFixed = desc.includes('cố định') || desc.includes('co dinh') || desc.includes('cố');
    const isCasual = desc.includes('vãng lai') || desc.includes('vang lai') || desc.includes('lẻ') || desc.includes('le');

    if (isFixed) {
      groups[key].fixedPrice = rule.price;
    } else if (isCasual) {
      groups[key].casualPrice = rule.price;
    } else {
      groups[key].defaultPrice = rule.price;
    }
  });

  const sortedRows = Object.values(groups)
    .map((g) => {
      let fixed = g.fixedPrice;
      let casual = g.casualPrice;

      if (fixed === null && casual === null && g.defaultPrice !== null) {
        casual = g.defaultPrice;
        fixed = g.defaultPrice;
      }

      return {
        daysText: g.dayGroup,
        daysOrder: g.daysOrder,
        timeSlot: `${formatOperatingHour(g.startHour)} - ${formatOperatingHour(g.endHour)}`,
        fixedPrice: fixed,
        casualPrice: casual,
      };
    })
    .sort((a, b) => {
      if (a.daysOrder !== b.daysOrder) return a.daysOrder - b.daysOrder;
      return a.timeSlot.localeCompare(b.timeSlot);
    });

  return sortedRows.map((row, index) => {
    const isFirstOfGroup = index === 0 || sortedRows[index - 1].daysText !== row.daysText;
    let rowSpan = 1;
    if (isFirstOfGroup) {
      let nextIdx = index + 1;
      while (nextIdx < sortedRows.length && sortedRows[nextIdx].daysText === row.daysText) {
        rowSpan++;
        nextIdx++;
      }
    }
    return { ...row, isFirstOfGroup, rowSpan };
  });
}

function formatPriceCell(value: number | null) {
  if (value === null) return '-';
  return (
    <>
      {value.toLocaleString('vi-VN')} <span className="pricing-table-vnd">đ</span>
    </>
  );
}

export default function PricingTable({
  priceRules,
  sportTypes = [],
  isDark = false,
  variant = 'default',
  operatingStartHour,
  operatingEndHour,
}: PricingTableProps) {
  if (!priceRules || priceRules.length === 0) {
    return (
      <div className={`pricing-table-empty ${isDark || variant === 'overlay' ? 'pricing-table-empty--dark' : ''}`}>
        Chưa cấu hình bảng giá sân.
      </div>
    );
  }

  // Group by sportType when rules specify distinct sports so each sport has its own clean table
  const rulesBySport = new Map<string, PriceRuleItem[]>();
  const fallbackSportName = sportTypes.length > 0 ? sportTypes.join(' & ') : 'Mặc định';

  priceRules.forEach((rule) => {
    const sport = rule.sportType?.trim() || fallbackSportName;
    const list = rulesBySport.get(sport) ?? [];
    list.push(rule);
    rulesBySport.set(sport, list);
  });

  const sections = Array.from(rulesBySport.entries()).map(([sportName, rules]) => ({
    sportName,
    rows: buildRowsForRules(rules, operatingStartHour, operatingEndHour),
  }));

  const isOverlay = variant === 'overlay';

  return (
    <div className="pricing-table-wrapper">
      {isOverlay ? (
        <div className="pricing-table-heading-left">Bảng giá sân</div>
      ) : (
        <div className="pricing-table-title">Bảng giá sân</div>
      )}

      {sections.map((section) => (
        <div key={section.sportName} className="pricing-table-section">
          {isOverlay && <div className="pricing-table-sport-title">{section.sportName}</div>}

          <div className={`pricing-table-container ${isOverlay ? 'pricing-table-container--overlay' : ''}`}>
            <table className="pricing-table-root">
              <thead>
                <tr>
                  <th colSpan={4} className="pricing-table-main-header">
                    {isOverlay ? 'Bảng giá sân' : section.sportName}
                  </th>
                </tr>
                <tr>
                  <th className="pricing-table-header">Thứ</th>
                  <th className="pricing-table-header">Khung giờ</th>
                  <th className="pricing-table-header">Cố định</th>
                  <th className="pricing-table-header pricing-table-header--last">Vãng lai</th>
                </tr>
              </thead>
              <tbody>
                {section.rows.map((row, idx) => (
                  <tr key={`${row.daysText}-${row.timeSlot}-${idx}`}>
                    {row.isFirstOfGroup && (
                      <td
                        rowSpan={row.rowSpan}
                        className="pricing-table-cell pricing-table-cell-day"
                      >
                        {row.daysText}
                      </td>
                    )}
                    <td className="pricing-table-cell">{row.timeSlot}</td>
                    <td className="pricing-table-cell pricing-table-cell-price">
                      {formatPriceCell(row.fixedPrice)}
                    </td>
                    <td className="pricing-table-cell pricing-table-cell-price pricing-table-cell-last">
                      {formatPriceCell(row.casualPrice)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ))}
    </div>
  );
}
