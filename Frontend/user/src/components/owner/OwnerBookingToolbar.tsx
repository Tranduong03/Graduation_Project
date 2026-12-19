import { Search } from 'lucide-react';
import type { BookingSortBy } from '../../hooks/useOwnerBookingFilterSort';

interface OwnerBookingToolbarProps {
  search: string;
  onSearchChange: (value: string) => void;
  sortBy: BookingSortBy;
  onSortChange: (value: BookingSortBy) => void;
  isSortOpen: boolean;
  onToggleSortOpen: () => void;
}

export default function OwnerBookingToolbar({
  search,
  onSearchChange,
  sortBy,
  onSortChange,
  isSortOpen,
  onToggleSortOpen,
}: OwnerBookingToolbarProps) {
  return (
    <div className="owner-search-sort-container">
      <div className="owner-search-bar-wrapper">
        <Search size={18} className="owner-search-icon" />
        <input
          type="text"
          placeholder="Tìm theo tên, Mã đơn..."
          value={search}
          onChange={(e) => onSearchChange(e.target.value)}
          className="owner-search-input"
        />
      </div>

      <div className="owner-sort-wrapper">
        <span>Sắp xếp:</span>
        <div className="owner-sort-select-wrapper" onClick={onToggleSortOpen}>
          <span className="owner-sort-select-val">{sortBy === 'DATE' ? 'Ngày đặt' : 'Mã đơn'}</span>
          <span className="owner-sort-arrow">
            <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
              <path d="M6 9l6 6 6-6" />
            </svg>
          </span>
          {isSortOpen && (
            <div className="owner-sort-dropdown-menu">
              <div
                className={`owner-sort-dropdown-item ${sortBy === 'CODE' ? 'active' : ''}`}
                onClick={(e) => {
                  e.stopPropagation();
                  onSortChange('CODE');
                }}
              >
                Mã đơn
              </div>
              <div className="owner-sort-dropdown-divider" />
              <div
                className={`owner-sort-dropdown-item ${sortBy === 'DATE' ? 'active' : ''}`}
                onClick={(e) => {
                  e.stopPropagation();
                  onSortChange('DATE');
                }}
              >
                Ngày đặt
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
