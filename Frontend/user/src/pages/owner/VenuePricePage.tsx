import { useNavigate, useParams } from 'react-router-dom';
import VenuePricingEditor from '../../components/venue/VenuePricingEditor';
import { usePriceRules, useVenueDetail } from '../../hooks/queries/useOwnerQueries';
import { useVenuePricingEditor } from '../../hooks/useVenuePricingEditor';
import styles from './CreateCourtPage.module.css';

export default function VenuePricePage() {
  const { id: venueId = '' } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const { data: venue, isLoading: loadingVenue } = useVenueDetail(venueId);
  const { data: priceRules, isLoading: loadingPrices } = usePriceRules(venueId);

  const editor = useVenuePricingEditor(venueId, venue, priceRules, loadingPrices, true);

  if (loadingVenue || loadingPrices) {
    return (
      <div className={`owner-venue-detail-page ${styles.fullGreenCentered}`}>
        <p>Đang tải dữ liệu cấu hình...</p>
      </div>
    );
  }

  if (!venue) {
    return (
      <div className={`owner-venue-detail-page ${styles.fullGreenCentered}`}>
        <p>Không tìm thấy thông tin cơ sở.</p>
      </div>
    );
  }

  return (
    <VenuePricingEditor
      editor={editor}
      onNavigateBack={() => navigate(`/owner/venues/${venue.id}?tab=pricing`)}
    />
  );
}
