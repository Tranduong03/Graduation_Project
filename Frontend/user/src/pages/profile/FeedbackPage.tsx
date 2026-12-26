import { useState, type ChangeEvent, type FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { AlertTriangle, FileClock, MessageSquarePlus, Upload, X } from 'lucide-react';
import SubPageHeader from '../../components/common/SubPageHeader';
import MainLayout from '../../components/layout/MainLayout';
import { usePublicVenues } from '../../hooks/queries/usePublicQueries';
import { useMyBookings } from '../../hooks/queries/useBookingQueries';
import { mediaService } from '../../services/mediaService';
import { reportService } from '../../services/reportService';
import { useToast } from '../../context/ToastContext';
import { getApiErrorMessage, REPORT_CATEGORY_LABELS, type ReportCategory } from '../../types';
import styles from './FeedbackPage.module.css';

const VENUE_CATEGORIES: ReportCategory[] = ['FRAUD', 'UNFAIR_CANCEL', 'FAKE_VENUE', 'QUALITY', 'OTHER'];

export default function FeedbackPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { toast } = useToast();

  const initialVenueId = searchParams.get('venueId') || '';
  const initialBookingId = searchParams.get('bookingId') || '';
  const initialCategoryParam = (searchParams.get('category') || '').toUpperCase();

  const [mode, setMode] = useState<'VENUE' | 'GENERAL'>(
    initialVenueId || initialBookingId || VENUE_CATEGORIES.includes(initialCategoryParam as ReportCategory)
      ? 'VENUE'
      : 'VENUE',
  );
  const [category, setCategory] = useState<ReportCategory>(
    VENUE_CATEGORIES.includes(initialCategoryParam as ReportCategory)
      ? (initialCategoryParam as ReportCategory)
      : initialBookingId
        ? 'UNFAIR_CANCEL'
        : 'FRAUD',
  );
  const [venueId, setVenueId] = useState(initialVenueId);
  const [bookingId, setBookingId] = useState(initialBookingId);
  const [description, setDescription] = useState('');
  const [evidenceUrls, setEvidenceUrls] = useState<string[]>([]);
  const [isUploading, setIsUploading] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const { data: venues = [] } = usePublicVenues();
  const { data: myBookings = [] } = useMyBookings();

  const handleUploadEvidence = async (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (evidenceUrls.length >= 4) {
      toast.warning('Chỉ đính kèm tối đa 4 ảnh minh chứng.');
      return;
    }

    setIsUploading(true);
    try {
      const uploaded = await mediaService.uploadImage(file);
      setEvidenceUrls((prev) => [...prev, uploaded.url]);
      toast.success('Đã tải ảnh minh chứng lên thành công.');
    } catch (err) {
      toast.error('Lỗi tải ảnh: ' + getApiErrorMessage(err));
    } finally {
      setIsUploading(false);
      e.target.value = '';
    }
  };

  const handleRemoveEvidence = (url: string) => {
    setEvidenceUrls((prev) => prev.filter((item) => item !== url));
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!description.trim()) {
      toast.warning('Vui lòng mô tả chi tiết sự việc hoặc góp ý của bạn.');
      return;
    }

    const finalCategory: ReportCategory = mode === 'GENERAL' ? 'GENERAL_FEEDBACK' : category;
    if (mode === 'VENUE' && !venueId && !bookingId) {
      toast.warning('Vui lòng chọn cơ sở sân hoặc đơn đặt sân liên quan.');
      return;
    }
    if (finalCategory === 'UNFAIR_CANCEL' && !bookingId) {
      toast.warning('Khiếu nại hủy đơn vô cớ bắt buộc chọn đơn đặt sân liên quan.');
      return;
    }

    setIsSubmitting(true);
    try {
      await reportService.createReport({
        venueId: mode === 'VENUE' && venueId ? venueId : null,
        bookingId: mode === 'VENUE' && bookingId ? bookingId : null,
        category: finalCategory,
        description: description.trim(),
        evidenceUrls,
      });
      toast.success('Đã gửi phản ánh/khiếu nại thành công! Admin sẽ xem xét và phản hồi.');
      navigate('/feedback/history');
    } catch (err) {
      toast.error(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <MainLayout>
      <div className="settings-page-wrapper">
        <SubPageHeader title="Góp ý & Báo cáo vi phạm" />
        <div className={styles.container}>
          <div className={styles.topBar}>
            <p className={styles.intro}>
              Phản ánh sân vi phạm (lừa đảo, hủy đơn vô cớ, sai thông tin) sẽ được Admin trực tiếp kiểm duyệt và xử lý.
            </p>
            <Link to="/feedback/history" className={styles.historyLink}>
              <FileClock size={16} /> Phiếu đã gửi
            </Link>
          </div>

          <div className={styles.modeTabs}>
            <button
              type="button"
              className={`${styles.modeTab} ${mode === 'VENUE' ? styles.modeTabActive : ''}`}
              onClick={() => setMode('VENUE')}
            >
              <AlertTriangle size={17} /> Báo cáo sân vi phạm
            </button>
            <button
              type="button"
              className={`${styles.modeTab} ${mode === 'GENERAL' ? styles.modeTabActive : ''}`}
              onClick={() => setMode('GENERAL')}
            >
              <MessageSquarePlus size={17} /> Góp ý chung hệ thống
            </button>
          </div>

          <form onSubmit={handleSubmit} className={styles.formCard}>
            {mode === 'VENUE' && (
              <>
                <div className={styles.field}>
                  <label className={styles.label}>
                    Loại vi phạm <span className={styles.required}>*</span>
                  </label>
                  <select
                    value={category}
                    onChange={(e) => setCategory(e.target.value as ReportCategory)}
                    className={styles.select}
                  >
                    {VENUE_CATEGORIES.map((cat) => (
                      <option key={cat} value={cat}>
                        {REPORT_CATEGORY_LABELS[cat]}
                      </option>
                    ))}
                  </select>
                </div>

                <div className={styles.field}>
                  <label className={styles.label}>
                    Cơ sở sân liên quan <span className={styles.required}>*</span>
                  </label>
                  <select
                    value={venueId}
                    onChange={(e) => setVenueId(e.target.value)}
                    className={styles.select}
                  >
                    <option value="">-- Chọn cơ sở sân --</option>
                    {venues.map((v) => (
                      <option key={v.id} value={v.id}>
                        {v.name} — {v.address}
                      </option>
                    ))}
                  </select>
                </div>

                <div className={styles.field}>
                  <label className={styles.label}>
                    Đơn đặt sân liên quan{' '}
                    {category === 'UNFAIR_CANCEL' ? <span className={styles.required}>*</span> : '(không bắt buộc)'}
                  </label>
                  <select
                    value={bookingId}
                    onChange={(e) => {
                      const nextId = e.target.value;
                      setBookingId(nextId);
                      const found = myBookings.find((b) => b.id === nextId);
                      if (found && !venueId) {
                        setVenueId(found.venueId);
                      }
                    }}
                    className={styles.select}
                  >
                    <option value="">-- Chọn đơn đặt sân của bạn --</option>
                    {myBookings.map((b) => (
                      <option key={b.id} value={b.id}>
                        {b.venueName} • {b.courtName} ({new Date(b.startTime).toLocaleDateString('vi-VN')}) [{b.status}]
                      </option>
                    ))}
                  </select>
                  {category === 'UNFAIR_CANCEL' && (
                    <span className={styles.helper}>
                      Bắt buộc chọn đơn đặt sân để Admin đối soát lịch sử hủy và ảnh bill chuyển khoản.
                    </span>
                  )}
                </div>
              </>
            )}

            <div className={styles.field}>
              <label className={styles.label}>
                Nội dung chi tiết <span className={styles.required}>*</span>
              </label>
              <textarea
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                placeholder={
                  mode === 'VENUE'
                    ? 'Mô tả cụ thể thời gian, sự việc, số tiền chuyển khoản hoặc thái độ vi phạm của sân...'
                    : 'Chia sẻ ý tưởng, lỗi gặp phải hoặc góp ý giúp SportConnect tốt hơn...'
                }
                className={styles.textarea}
                required
              />
            </div>

            <div className={styles.field}>
              <label className={styles.label}>Ảnh minh chứng (tối đa 4 ảnh)</label>
              <div className={styles.uploadRow}>
                <label className={styles.uploadBtn}>
                  <Upload size={15} />
                  <span>{isUploading ? 'Đang tải ảnh...' : 'Tải ảnh minh chứng'}</span>
                  <input
                    type="file"
                    accept="image/*"
                    disabled={isUploading}
                    onChange={handleUploadEvidence}
                    className={styles.hiddenInput}
                  />
                </label>
                <span className={styles.helper}>Hỗ trợ ảnh chụp bill chuyển khoản, tin nhắn, ảnh sân...</span>
              </div>

              {evidenceUrls.length > 0 && (
                <div className={styles.evidenceGrid}>
                  {evidenceUrls.map((url) => (
                    <div key={url} className={styles.evidenceItem}>
                      <img src={url} alt="Minh chứng" className={styles.evidenceImg} />
                      <button
                        type="button"
                        onClick={() => handleRemoveEvidence(url)}
                        className={styles.removeImgBtn}
                        aria-label="Xóa ảnh"
                      >
                        <X size={13} />
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </div>

            <button type="submit" disabled={isSubmitting || isUploading} className={styles.submitBtn}>
              {isSubmitting ? 'Đang gửi phiếu...' : 'Gửi phản ánh tới Admin'}
            </button>
          </form>
        </div>
      </div>
    </MainLayout>
  );
}
