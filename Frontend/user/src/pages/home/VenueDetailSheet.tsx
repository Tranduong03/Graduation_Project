import React, { useState, useEffect, useRef } from 'react';
import { createPortal } from 'react-dom';
import { useNavigate } from 'react-router-dom';
import { Share2, Heart, MapPin, Clock, Star, Phone, ArrowLeft, Check } from 'lucide-react';
import { useTabDirection, TabContentSlider } from '../../components/ui/AnimatedTabs';
import { usePublicVenueDetail, useSportCategories } from '../../hooks/queries/usePublicQueries';
import { useVenueReviews } from '../../hooks/queries/useReviewQueries';
import { getSportEmojiFromCategories, getSportColorFromCategories } from '../../utils/sport';
import { InfoTab, PricingTab, ImagesTab, ReviewsTab, TermsTab } from '../../components/venue';
import { formatOperatingHour } from '../../utils/time';

interface VenueDetailSheetProps {
  venueId: string | null;
  isOpen: boolean;
  onClose: () => void;
  favorites?: string[];
  onToggleFavorite?: (venueId: string) => void;
}

export default function VenueDetailSheet({
  venueId,
  isOpen,
  onClose,
  favorites = [],
  onToggleFavorite
}: VenueDetailSheetProps) {
  const navigate = useNavigate();
  const [sheetState, setSheetState] = useState<'closed' | 'half' | 'full'>('closed');

  // Touch Gestures State
  const [isDragging, setIsDragging] = useState(false);
  const [startY, setStartY] = useState(0);
  const [startX, setStartX] = useState(0);
  const [translateY, setTranslateY] = useState(typeof window !== 'undefined' ? window.innerHeight : 1000);
  const [isTransitioning, setIsTransitioning] = useState(true);

  // Tabs
  type SheetTab = 'info' | 'services' | 'images' | 'rules' | 'reviews';
  const tabsOrder: SheetTab[] = ['info', 'services', 'images', 'rules', 'reviews'];
  const { activeTab, direction, changeTab, setActiveTab } = useTabDirection<SheetTab>('info', tabsOrder);
  const activeTabIndex = Math.max(0, tabsOrder.indexOf(activeTab));
  const [copied, setCopied] = useState(false);
  const tabTransition = { type: 'tween' as const, ease: 'easeOut' as const, duration: 0.22 };

  // Refs
  const sheetRef = useRef<HTMLDivElement>(null);
  const scrollContainerRef = useRef<HTMLDivElement>(null);

  // Fetch Data (only query if venueId is present)
  const { data: venue, isLoading: loadingVenue } = usePublicVenueDetail(venueId || '');
  const { data: reviews = [] } = useVenueReviews(venueId || '');
  const { data: sportsData = [] } = useSportCategories();

  // Sync state with isOpen prop
  const openScopeKey = `${isOpen}_${venueId ?? ''}`;
  const [prevOpenScopeKey, setPrevOpenScopeKey] = useState(openScopeKey);
  if (prevOpenScopeKey !== openScopeKey) {
    setPrevOpenScopeKey(openScopeKey);
    if (isOpen && venueId) {
      setSheetState('half');
      setActiveTab('info');
    } else {
      setSheetState('closed');
    }
  }

  // Reset scroll container to top when opened
  useEffect(() => {
    if (isOpen) {
      const timer = setTimeout(() => {
        if (scrollContainerRef.current) {
          scrollContainerRef.current.scrollTop = 0;
        }
      }, 50);
      return () => clearTimeout(timer);
    }
  }, [isOpen, venueId]);

  // Calculate snap positions in pixels
  // - closed: translates the entire sheet down (height of sheet = 91% viewport)
  // - half: translates sheet down by 41% viewport, leaving 50% visible
  // - full: translateY = 0, leaving 91% viewport visible
  const getSnapPx = (state: 'closed' | 'half' | 'full', height: number) => {
    if (state === 'closed') return height;
    if (state === 'half') return Math.max(0, height - (window.innerHeight * 0.5));
    return 0; // full
  };

  // Initialize or handle resize
  useEffect(() => {
    if (sheetRef.current) {
      const height = sheetRef.current.offsetHeight;
      setTranslateY(getSnapPx(sheetState, height));
    }
  }, [sheetState, isOpen]);

  const handleTouchStart = (e: React.TouchEvent) => {
    const target = e.target as HTMLElement;
    if (target.closest('button') || target.closest('a') || target.closest('input') || target.closest('select')) {
      return;
    }

    const touch = e.touches[0];
    setStartY(touch.clientY);
    setStartX(touch.clientX);
    setIsDragging(true);
    setIsTransitioning(false);
  };

  const handleTouchMove = (e: React.TouchEvent) => {
    if (!isDragging || !sheetRef.current) return;
    const touch = e.touches[0];
    const diffY = touch.clientY - startY;
    const diffX = touch.clientX - startX;
    const height = sheetRef.current.offsetHeight;

    // Resolve gesture conflict: if horizontal swipe is stronger than vertical swipe/drag,
    // ignore this touch move event for dragging the bottom sheet.
    if (Math.abs(diffX) > Math.abs(diffY)) {
      return;
    }

    if (sheetState === 'half') {
      // Swiping UP (diffY < -15) triggers FULL state (91% height) immediately
      if (diffY < -15) {
        setIsDragging(false);
        snapTo('full');
      }
      // Swiping down is blocked at half state
      return;
    }

    if (sheetState === 'full') {
      // At full state, only allow dragging DOWN (diffY > 0)
      const scrollEl = scrollContainerRef.current;
      const isScrolledToTop = scrollEl ? scrollEl.scrollTop === 0 : true;

      const isTouchingHeader = (e.target as HTMLElement).closest('.bottom-sheet-floating-header') ||
        (e.target as HTMLElement).closest('.bottom-sheet-drag-handle-container') ||
        (e.target as HTMLElement).closest('.bottom-sheet-fixed-header');

      if (diffY > 0 && (isTouchingHeader || isScrolledToTop)) {
        if (e.cancelable) e.preventDefault();
        const constrainedY = Math.max(0, Math.min(height, diffY));
        setTranslateY(constrainedY);
      }
    }
  };

  const handleTouchEnd = () => {
    if (!isDragging || !sheetRef.current) return;
    setIsDragging(false);
    setIsTransitioning(true);

    if (sheetState === 'full') {
      // Dragged down past 100px: Close completely. Otherwise: Snap back to full height.
      if (translateY > 100) {
        snapTo('closed');
      } else {
        snapTo('full');
      }
    }
  };

  // Helper to programmatically snap
  const snapTo = (state: 'closed' | 'half' | 'full') => {
    setIsTransitioning(true);
    setSheetState(state);
    if (sheetRef.current) {
      setTranslateY(getSnapPx(state, sheetRef.current.offsetHeight));
    }
    if (state === 'closed') {
      setTimeout(() => {
        onClose();
      }, 350);
    }
  };

  const handleCopyLink = () => {
    const linkText = `https://datlich.sportconnect.vn/san/${venue?.id || ''}`;
    navigator.clipboard.writeText(linkText);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };




  const renderSportBadges = (sportTypes: string[]) => {
    const list = sportTypes || [];
    if (list.length === 0) return null;

    const getBadgeStyle = (sport: string) => {
      const color = getSportColorFromCategories(sport, sportsData);
      return {
        backgroundColor: color,
        color: '#ffffff',
        borderColor: color
      };
    };

    if (list.length <= 2) {
      return (
        <div style={{ display: 'flex', gap: '2px', flexWrap: 'wrap' }}>
          {list.map((sport, idx) => (
            <span key={idx} className="venue-sheet-badge-left" style={getBadgeStyle(sport)}>
              {getSportEmojiFromCategories(sport, sportsData)} {sport}
            </span>
          ))}
        </div>
      );
    } else {
      return (
        <div style={{ display: 'flex', gap: '5px', flexWrap: 'wrap' }}>
          <span className="venue-sheet-badge-left" style={getBadgeStyle(list[0])}>
            {getSportEmojiFromCategories(list[0], sportsData)} {list[0]}
          </span>
          <span className="venue-sheet-badge-left" style={getBadgeStyle(list[1])}>
            {getSportEmojiFromCategories(list[1], sportsData)} {list[1]}
          </span>
          <span className="venue-sheet-badge-left" style={getBadgeStyle(list[1])}>
            {getSportEmojiFromCategories(list[2], sportsData)} {list[2]}
          </span>
          <span className="venue-sheet-badge-left" style={{ background: 'rgba(255,255,255,0.8)', color: '#545a63ff', borderColor: 'rgba(255,255,255,0.8)' }}>
            {list.length - 3}+
          </span>
        </div>
      );
    }
  };

  const handleBackdropClick = () => snapTo('closed');

  const inlineStyles = {
    transform: `translate(-50%, ${translateY}px)`
  };

  if (!isOpen && sheetState === 'closed') {
    return null;
  }

  return createPortal(
    <>
      <div
        className={`bottom-sheet-backdrop ${sheetState !== 'closed' ? 'open' : ''}`}
        onClick={handleBackdropClick}
      />

      <div
        ref={sheetRef}
        className={`bottom-sheet state-${sheetState} ${isTransitioning ? 'transitioning' : ''}`}
        style={inlineStyles}
        onTouchStart={handleTouchStart}
        onTouchMove={handleTouchMove}
        onTouchEnd={handleTouchEnd}
      >
        <div className="bottom-sheet-drag-handle-container">
          <div className="bottom-sheet-drag-handle" />
        </div>

        {loadingVenue ? (
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100%', padding: 24 }}>
            <span style={{ fontSize: 15, color: '#64748b' }}>Đang tải thông tin sân...</span>
          </div>
        ) : venue ? (
          <>
            <div className="bottom-sheet-floating-header">
              <button className="bottom-sheet-close-btn" onClick={() => snapTo('closed')}>
                <ArrowLeft size={20} />
              </button>
              <div className="bottom-sheet-header-right-actions">
                <button className="bottom-sheet-action-btn" style={{ marginRight: 4 }} onClick={handleCopyLink}>
                  {copied ? <Check size={18} color="#10b981" /> : <Share2 size={18} />}
                </button>
                <button
                  className="bottom-sheet-action-btn"
                  style={{
                    marginRight: 8,
                    color: favorites.includes(venue.id) ? '#ef4444' : undefined,
                    backgroundColor: favorites.includes(venue.id) ? '#fee2e2' : undefined
                  }}
                  onClick={() => onToggleFavorite && onToggleFavorite(venue.id)}
                >
                  <Heart
                    size={18}
                    fill={favorites.includes(venue.id) ? '#ef4444' : 'none'}
                    color={favorites.includes(venue.id) ? '#ef4444' : 'currentColor'}
                  />
                </button>
                <button
                  className="bottom-sheet-book-header-btn"
                  onClick={() => {
                    navigate(`/UserBooking?venueId=${venue.id}`);
                  }}
                >
                  Đặt lịch
                </button>
              </div>
            </div>

            <div className="bottom-sheet-fixed-header">
              <div
                className="bottom-sheet-cover-bg"
                style={{
                  backgroundImage: venue.coverUrl ? `url(${venue.coverUrl})` : (venue.avatarUrl ? `url(${venue.avatarUrl})` : 'none'),
                  backgroundColor: '#A8DADC'
                }}
              />

              <div className="venue-sheet-card">
                <div className="venue-sheet-rating-pill">
                  <Star size={14} fill="#fff" color="#fff" />
                  <span>{venue.rating || 5.0} ({venue.reviewCount || 0} đánh giá)</span>
                </div>

                <div className="venue-sheet-header-row">
                  <div className="venue-sheet-avatar-left">
                    {venue.avatarUrl ? (
                      <img src={venue.avatarUrl} alt="Logo" />
                    ) : (
                      <div className="venue-sheet-avatar-placeholder">
                        {venue.name?.substring(0, 2).toUpperCase() || 'SC'}
                      </div>
                    )}
                  </div>
                  <div className="venue-sheet-title-info-right">
                    <h2 className="venue-sheet-title-left">{venue.name}</h2>
                    {renderSportBadges(venue.sportTypes)}
                  </div>
                </div>

                <hr className="venue-sheet-divider" />

                {/* Details List */}
                <div className="venue-sheet-details-list">
                  <div className="venue-sheet-detail-row">
                    <MapPin size={16} className="venue-sheet-detail-icon" />
                    <span className="venue-sheet-detail-text">{venue.address}</span>
                  </div>

                  <div className="venue-sheet-detail-row">
                    <Clock size={16} className="venue-sheet-detail-icon" />
                    <span className="venue-sheet-detail-text">Mở cửa: {formatOperatingHour(venue.operatingStartHour)} - {formatOperatingHour(venue.operatingEndHour)}</span>
                  </div>

                  {/* Contact Hotline row */}
                  <div className="venue-sheet-detail-row" style={{ alignItems: 'flex-start' }}>
                    <Phone size={16} className="venue-sheet-detail-icon" style={{ marginTop: '2px' }} />
                    <div className="venue-sheet-contacts-col">
                      {venue.contactPhone ? (
                        <a href={`tel:${venue.contactPhone}`} className="venue-sheet-contact-link">
                          Liên hệ: {venue.contactPhone}
                        </a>
                      ) : (
                        <span className="venue-sheet-contact-placeholder">
                          Liên hệ: chưa cập nhật
                        </span>
                      )}

                      {venue.contactPhone2 ? (
                        <a href={`tel:${venue.contactPhone2}`} className="venue-sheet-contact-link">
                          Liên hệ: {venue.contactPhone2}
                        </a>
                      ) : (
                        <span className="venue-sheet-contact-placeholder">
                          Liên hệ: chưa cập nhật
                        </span>
                      )}
                    </div>
                  </div>
                </div>
              </div>
            </div>

            {/* Scrollable Body (Only tabs and their contents) */}
            <div className="bottom-sheet-body" ref={scrollContainerRef}>
              {/* Tabs */}
              <div className="sheet-tabs-container">
                <div className="sheet-tab-header-list">
                  {(
                    [
                      { id: 'info', label: 'Thông tin' },
                      { id: 'services', label: 'Dịch vụ' },
                      { id: 'images', label: 'Hình ảnh' },
                      { id: 'rules', label: 'Điều khoản' },
                      { id: 'reviews', label: 'Đánh giá' },
                    ] as const
                  ).map((tab) => {
                    const isActive = activeTab === tab.id;
                    return (
                      <button
                        key={tab.id}
                        type="button"
                        className={`sheet-tab-btn ${isActive ? 'active' : ''}`}
                        onClick={() => changeTab(tab.id)}
                      >
                        {tab.label}
                      </button>
                    );
                  })}
                  <div
                    className="sheet-tab-underline"
                    style={{ transform: `translateX(${activeTabIndex * 100}%)` }}
                  />
                </div>

                <TabContentSlider 
                  activeTab={activeTab} 
                  direction={direction} 
                  className="sheet-tab-pane"
                  transition={tabTransition}
                  enableSwipe={true}
                  tabs={tabsOrder}
                  onTabChange={(tab) => changeTab(tab as SheetTab)}
                  style={{ display: 'flex', flexDirection: 'column', flex: 1, minHeight: '350px' }}
                  contentStyle={{ display: 'flex', flexDirection: 'column', flex: 1 }}
                >
                  {activeTab === 'info' && (
                    <InfoTab
                      venue={venue}
                      isOwner={false}
                      copied={copied}
                      onCopyLink={handleCopyLink}
                      onlineLink={`https://datlich.sportconnect.vn/san/${venue.id || ''}`}
                    />
                  )}

                  {activeTab === 'services' && (
                    <PricingTab
                      venue={venue}
                      priceRules={venue?.priceRules || []}
                      isOwner={false}
                    />
                  )}

                  {activeTab === 'images' && (
                    <ImagesTab
                      galleryImages={venue.galleryImages || []}
                      isOwner={false}
                    />
                  )}

                  {activeTab === 'rules' && (
                    <TermsTab
                      isOwner={false}
                    />
                  )}

                  {activeTab === 'reviews' && (
                    <ReviewsTab
                      reviews={reviews || []}
                      isOwner={false}
                    />
                  )}
                </TabContentSlider>
              </div>
            </div>
          </>
        ) : (
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'center', height: '100%', padding: 24 }}>
            <span style={{ fontSize: 15, color: '#64748b' }}>Không tìm thấy thông tin sân.</span>
          </div>
        )}
      </div>
    </>,
    document.body
  );
}
