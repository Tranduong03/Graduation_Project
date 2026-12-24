import React from 'react';
import './BookingGrid.css';

interface TimeSlot {
  startTime: string;
  endTime: string;
  price: number;
  isAvailable: boolean;
  slotStatus?: 'AVAILABLE' | 'HELD_BY_ME' | 'HELD_BY_OTHER' | 'BOOKED';
  holdExpiresAt?: string | null;
}

interface CourtAvailability {
  courtId: string;
  courtName: string;
  sportType?: string;
  timeSlots: TimeSlot[];
}

interface BookingGridProps {
  courtsAvailability: CourtAvailability[];
  selectedSlots: {
    courtId: string;
    courtName: string;
    startTime: string;
    endTime: string;
    price: number;
  }[];
  onSlotClick: (courtId: string, courtName: string, slot: TimeSlot) => void;
  loadingAvailability?: boolean;
  sportsCategories?: { name: string }[];
}

export default function BookingGrid({
  courtsAvailability = [],
  selectedSlots = [],
  onSlotClick,
  loadingAvailability = false,
  sportsCategories = [],
}: BookingGridProps) {

  const containerRef = React.useRef<HTMLDivElement>(null);

  const minAllowedTime = React.useMemo(() => {
    const now = new Date();
    const m = now.getMinutes();
    const rounded = new Date(now);
    if (m === 0) {
      rounded.setMinutes(0, 0, 0);
    } else if (m <= 30) {
      rounded.setMinutes(30, 0, 0);
    } else {
      rounded.setHours(now.getHours() + 1, 0, 0, 0);
    }
    return rounded;
  }, []);


  const formatTimeHeader = (timeStr: string) => {
    const dateObj = new Date(timeStr);
    const hours = dateObj.getHours();
    const minutes = dateObj.getMinutes().toString().padStart(2, '0');
    return `${hours}:${minutes}`;
  };

  // Grouping logic based on court object
  const getGroupForCourt = (court: CourtAvailability) => {
    if (court.sportType) {
      return court.sportType;
    }

    const nameLower = court.courtName.toLowerCase().trim();

    // 1. Try matching with database sportsCategories
    if (sportsCategories && sportsCategories.length > 0) {
      const match = sportsCategories.find(cat => {
        const catNameLower = cat.name.toLowerCase().trim();
        // Check both directions or word overlap
        return nameLower.includes(catNameLower) || catNameLower.includes(nameLower) ||
          (catNameLower === 'quần vợt' && nameLower.includes('tennis'));
      });
      if (match) return match.name;
    }

    // 2. Default fallbacks
    if (nameLower.includes('cầu lông') || nameLower.includes('badminton') || nameLower.includes('cl')) {
      return 'Cầu lông';
    }
    if (nameLower.includes('pickleball') || nameLower.includes('pb')) {
      return 'Pickleball';
    }
    if (nameLower.includes('bóng rổ') || nameLower.includes('basketball') || nameLower.includes('br') || nameLower.includes('bb')) {
      return 'Bóng rổ';
    }
    if (nameLower.includes('bóng đá') || nameLower.includes('football') || nameLower.includes('soccer') || nameLower.includes('sân 5') || nameLower.includes('sân 7')) {
      return 'Bóng đá';
    }
    if (nameLower.includes('tennis') || nameLower.includes('quần vợt')) {
      return 'Quần vợt';
    }

    return 'Khác';
  };

  const getSlotStatus = (slot: TimeSlot) => {
    if (slot.slotStatus === 'HELD_BY_OTHER' || slot.slotStatus === 'BOOKED') {
      return 'booked';
    }
    if (slot.isAvailable) {
      return 'available';
    }
    return 'booked';
  };

  React.useEffect(() => {
    if (loadingAvailability || courtsAvailability.length === 0) return;

    const firstCourt = courtsAvailability[0];
    if (!firstCourt || !firstCourt.timeSlots) return;

    // Priority 1: First future available slot
    let targetIndex = firstCourt.timeSlots.findIndex((slot) => {
      const isPastSlot = new Date(slot.startTime) < minAllowedTime;
      return !isPastSlot && slot.isAvailable;
    });

    // Priority 2: First future slot (first slot not in the past)
    if (targetIndex === -1) {
      targetIndex = firstCourt.timeSlots.findIndex(slot => {
        return new Date(slot.startTime) >= minAllowedTime;
      });
    }

    if (targetIndex === -1) return;

    if (containerRef.current) {
      const cellWidth = 37; // --grid-cell-width in BookingGrid.css
      const scrollOffset = Math.max(0, targetIndex * cellWidth - 40);
      
      setTimeout(() => {
        if (containerRef.current) {
          containerRef.current.scrollTo({
            left: scrollOffset,
            behavior: 'smooth'
          });
        }
      }, 100);
    }
  }, [courtsAvailability, loadingAvailability, minAllowedTime]);

  if (loadingAvailability) {
    return (
      <div className="grid-loading-container">
        Đang tải dữ liệu lịch trống...
      </div>
    );
  }

  if (courtsAvailability.length === 0) {
    return (
      <div className="grid-loading-container">
        Cơ sở này hiện chưa cấu hình sân con hoạt động.
      </div>
    );
  }

  // Pre-process grouping
  const groupedCourts: { [key: string]: typeof courtsAvailability } = {};
  courtsAvailability.forEach((court) => {
    const groupName = getGroupForCourt(court);
    if (!groupedCourts[groupName]) {
      groupedCourts[groupName] = [];
    }
    groupedCourts[groupName].push(court);
  });

  const timeSlotsCount = courtsAvailability[0]?.timeSlots?.length || 0;

  // Render rows dynamically using rowSpan and spacing separator rows
  const renderedRows: React.ReactNode[] = [];
  const groupsList = Object.keys(groupedCourts);

  groupsList.forEach((groupName, groupIdx) => {
    const courtsInGroup = groupedCourts[groupName];
    const isSingleCourt = courtsInGroup.length === 1;

    courtsInGroup.forEach((court, courtIndex) => {
      renderedRows.push(
        <tr key={court.courtId}>
          {isSingleCourt ? (
            /* Merged Category + Court cell when there's only 1 court in the group */
            <td colSpan={2} className="sticky-court-cell-merged">
              <div className="sticky-court-text">
                Sân {groupName}
              </div>
            </td>
          ) : (
            <>
              {/* Vertical Category Column - only render on first court in the group */}
              {courtIndex === 0 && (
                <td
                  rowSpan={courtsInGroup.length}
                  className="sticky-category-cell"
                >
                  <div className="vertical-category-text">
                    {groupName}
                  </div>
                </td>
              )}

              {/* Sub-Court Name Column */}
              <td className="sticky-court-cell">
                <div className="sticky-court-text">
                  {court.courtName}
                </div>
              </td>
            </>
          )}

          {/* Time Slots Cells */}
          {court.timeSlots.map((slot, idx) => {
            const isSlotSelected = (targetCourtId: string, targetStartTime: string) =>
              new Date(targetStartTime) >= minAllowedTime &&
              selectedSlots.some(
                (s) => s.courtId === targetCourtId && s.startTime === targetStartTime
              );

            const isSelected = isSlotSelected(court.courtId, slot.startTime);

            // Adjacency checking for seamless horizontal merge & single shared vertical border
            const isLeftSelected =
              isSelected &&
              idx > 0 &&
              isSlotSelected(court.courtId, court.timeSlots[idx - 1].startTime);
            const isRightSelected =
              isSelected &&
              idx < court.timeSlots.length - 1 &&
              isSlotSelected(court.courtId, court.timeSlots[idx + 1].startTime);

            const prevCourt = courtIndex > 0 ? courtsInGroup[courtIndex - 1] : null;
            const prevCourtSlot = prevCourt?.timeSlots[idx];
            const isTopSelected = Boolean(
              isSelected &&
                prevCourt &&
                prevCourtSlot &&
                isSlotSelected(prevCourt.courtId, prevCourtSlot.startTime)
            );

            const status = getSlotStatus(slot);

            const positionClasses = [
              idx === 0 ? 'first-slot' : '',
              courtIndex === 0 ? 'first-group-row' : '',
            ]
              .filter(Boolean)
              .join(' ');

            const selectedClasses = [
              isLeftSelected ? 'adj-left' : '',
              isRightSelected ? 'adj-right' : '',
              isTopSelected ? 'adj-top' : '',
            ]
              .filter(Boolean)
              .join(' ');

            const isPastSlot = new Date(slot.startTime) < minAllowedTime;
            const stateClass = isPastSlot
              ? `past-disabled ${status}`
              : isSelected
                ? `selected ${selectedClasses}`
                : status;

            const canSelect = !isPastSlot && slot.isAvailable;

            return (
              <td
                key={idx}
                className={`slot-td ${positionClasses} ${stateClass}`}
                onClick={() => canSelect && onSlotClick(court.courtId, court.courtName, slot)}
                title={isPastSlot 
                  ? (status === 'booked' ? 'Đã được đặt (Giờ đã qua)' : 'Không thể đặt giờ đã qua') 
                  : (slot.isAvailable ? `Giá: ${slot.price.toLocaleString('vi-VN')}đ` : 'Đã được đặt')}
              >
                <div className="slot-inner" />
              </td>
            );
          })}
          {/* End zone cell */}
          <td className="grid-end-zone-td" />
        </tr>
      );
    });

    // Add separator row after each group except the last one
    if (groupIdx < groupsList.length - 1) {
      renderedRows.push(
        <tr key={`sep-${groupName}`} className="separator-row">
          <td className="separator-cell-sticky" colSpan={2} />
          <td className="separator-cell" colSpan={timeSlotsCount + 1} />
        </tr>
      );
    }
  });

  return (
    <div ref={containerRef} className="booking-grid-wrapper">
      <table className="booking-table">
        <colgroup>
          <col className="col-category" />
          <col className="col-court" />
          {courtsAvailability[0]?.timeSlots?.map((_, idx) => (
            <col key={idx} className="col-slot" />
          ))}
          <col className="col-end-zone" />
        </colgroup>
        <thead>
          <tr>
            {/* Spans category column and subcourt name column */}
            <th colSpan={2} className="sticky-corner-header" />

            {/* Time points ruler markings */}
            {courtsAvailability[0]?.timeSlots?.map((slot, idx) => {
              const timeStr = formatTimeHeader(slot.startTime);
              const endTimeStr = formatTimeHeader(slot.endTime);
              const isLast = idx === timeSlotsCount - 1;

              return (
                <th key={idx} className="ruler-header-cell">
                  {/* Left tick */}
                  <div className="ruler-tick" />

                  {/* Time label centered over the left border */}
                  <div className="ruler-time-text">
                    {timeStr}
                  </div>

                  {/* Render end time label for the very last column's right border */}
                  {isLast && (
                    <>
                      <div className="ruler-tick-end" />
                      <div className="ruler-time-text-end">
                        {endTimeStr}
                      </div>
                    </>
                  )}
                </th>
              );
            })}
            {/* End zone header cell */}
            <th className="ruler-end-header-cell" />
          </tr>
        </thead>
        <tbody>
          {renderedRows}
        </tbody>
      </table>
    </div>
  );
}
