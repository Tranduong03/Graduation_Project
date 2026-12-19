import { useState } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import VenuePricingEditor from '../../components/venue/VenuePricingEditor';
import { useCourts, usePriceRules, useVenueDetail } from '../../hooks/queries/useOwnerQueries';
import { useVenuePricingEditor } from '../../hooks/useVenuePricingEditor';
import OwnerLayout from './OwnerLayout';
import VenueCourtsTab from './components/VenueCourtsTab';
import VenueProfileTab from './components/VenueProfileTab';
import styles from './CreateCourtPage.module.css';

type ConfigTab = 'courts' | 'pricing' | 'profile';

function parseTabParam(raw: string | null): ConfigTab {
  if (raw === 'pricing' || raw === 'profile' || raw === 'courts') {
    return raw;
  }
  return 'courts';
}

export default function CreateCourtPage() {
  const { id: venueId = '' } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();

  const urlTab = parseTabParam(searchParams.get('tab'));
  const [syncedUrlTab, setSyncedUrlTab] = useState<ConfigTab>(urlTab);
  const [activeTab, setActiveTab] = useState<ConfigTab>(urlTab);

  if (urlTab !== syncedUrlTab) {
    setSyncedUrlTab(urlTab);
    setActiveTab(urlTab);
  }

  const { data: venue, isLoading: loadingVenue } = useVenueDetail(venueId);
  const { data: courts, isLoading: loadingCourts } = useCourts(venueId);
  const { data: priceRules, isLoading: loadingPrices } = usePriceRules(venueId);

  const pricingEditor = useVenuePricingEditor(
    venueId,
    venue,
    priceRules,
    loadingPrices,
    activeTab === 'pricing'
  );

  if (loadingVenue) {
    return (
      <OwnerLayout title="Cấu hình Sân" subtitle="Đang tải dữ liệu...">
        <div className="admin-loading">
          <div className="admin-spinner" />
        </div>
      </OwnerLayout>
    );
  }

  if (!venue) {
    return (
      <OwnerLayout title="Không tìm thấy sân">
        <p>Vui lòng quay lại danh sách sân.</p>
      </OwnerLayout>
    );
  }

  if (activeTab === 'pricing') {
    return (
      <VenuePricingEditor
        editor={pricingEditor}
        onNavigateBack={() => navigate(`/owner/venues/${venue.id}?tab=pricing`)}
      />
    );
  }

  return (
    <OwnerLayout
      title={`Cấu hình: ${venue.name}`}
      showSystemHeader={true}
      showBottomNav={false}
    >
      <div className={`admin-tabs ${styles.tabsBar}`}>
        <button
          type="button"
          className={`admin-tab-btn ${styles.tabBtn} ${activeTab === 'courts' ? `active ${styles.tabBtnActive}` : ''}`}
          onClick={() => setActiveTab('courts')}
        >
          Danh sách Sân con
        </button>
        <button
          type="button"
          className={`admin-tab-btn ${styles.tabBtn} ${activeTab === 'profile' ? `active ${styles.tabBtnActive}` : ''}`}
          onClick={() => setActiveTab('profile')}
        >
          Thông tin cơ sở
        </button>
      </div>

      {activeTab === 'courts' && (
        <VenueCourtsTab
          venueId={venueId}
          venue={venue}
          courts={courts}
          loadingCourts={loadingCourts}
        />
      )}

      {activeTab === 'profile' && <VenueProfileTab venueId={venueId} venue={venue} />}
    </OwnerLayout>
  );
}
