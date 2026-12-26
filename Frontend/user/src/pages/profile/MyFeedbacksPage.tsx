import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Plus } from 'lucide-react';
import SubPageHeader from '../../components/common/SubPageHeader';
import MainLayout from '../../components/layout/MainLayout';
import { reportService } from '../../services/reportService';
import {
  REPORT_CATEGORY_LABELS,
  REPORT_STATUS_LABELS,
  type VenueReportDto,
} from '../../types';
import styles from './MyFeedbacksPage.module.css';

function getStatusClassName(status: string): string {
  switch (status.toUpperCase()) {
    case 'INVESTIGATING':
      return styles.statusInvestigating;
    case 'RESOLVED':
      return styles.statusResolved;
    case 'DISMISSED':
      return styles.statusDismissed;
    default:
      return styles.statusOpen;
  }
}

export default function MyFeedbacksPage() {
  const [reports, setReports] = useState<VenueReportDto[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let active = true;
    reportService
      .getMyReports()
      .then((data) => {
        if (active) setReports(data);
      })
      .catch(() => {
        if (active) setReports([]);
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  return (
    <MainLayout>
      <div className="settings-page-wrapper">
        <SubPageHeader title="Phiếu góp ý & phản ánh đã gửi" />
        <div className={styles.container}>
          <div className={styles.topBar}>
            <p className={styles.countText}>
              Tổng cộng: <strong>{reports.length}</strong> phiếu phản ánh / góp ý
            </p>
            <Link to="/feedback" className={styles.newBtn}>
              <Plus size={15} /> Gửi phiếu mới
            </Link>
          </div>

          {isLoading ? (
            <div className={styles.emptyBox}>Đang tải danh sách phiếu đã gửi...</div>
          ) : reports.length === 0 ? (
            <div className={styles.emptyBox}>
              Bạn chưa gửi phiếu góp ý hoặc báo cáo vi phạm nào.
            </div>
          ) : (
            <div className={styles.list}>
              {reports.map((report) => (
                <div key={report.id} className={styles.card}>
                  <div className={styles.cardHeader}>
                    <span className={styles.categoryBadge}>
                      {REPORT_CATEGORY_LABELS[report.category] || report.category}
                    </span>
                    <span className={getStatusClassName(report.status)}>
                      {REPORT_STATUS_LABELS[report.status] || report.status}
                    </span>
                  </div>

                  {report.venueName && (
                    <div className={styles.venueRow}>Sân liên quan: {report.venueName}</div>
                  )}

                  <p className={styles.description}>{report.description}</p>

                  {report.evidenceUrls.length > 0 && (
                    <div className={styles.evidenceRow}>
                      {report.evidenceUrls.map((url) => (
                        <a key={url} href={url} target="_blank" rel="noreferrer">
                          <img src={url} alt="Minh chứng" className={styles.evidenceThumb} />
                        </a>
                      ))}
                    </div>
                  )}

                  {report.adminNote && (
                    <div className={styles.adminNoteBox}>
                      <strong>Phản hồi từ Admin:</strong> {report.adminNote}
                    </div>
                  )}

                  <div className={styles.metaDate}>
                    Gửi lúc: {new Date(report.createdAt).toLocaleString('vi-VN')}
                    {report.resolvedAt &&
                      ` • Xử lý lúc: ${new Date(report.resolvedAt).toLocaleString('vi-VN')}`}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </MainLayout>
  );
}
