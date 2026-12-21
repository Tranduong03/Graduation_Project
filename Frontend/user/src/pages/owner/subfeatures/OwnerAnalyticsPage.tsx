import { useQuery } from '@tanstack/react-query';
import { TrendingUp } from 'lucide-react';
import OwnerLayout from '../OwnerLayout';
import { useActiveOwnerVenue } from '../../../hooks/useActiveOwnerVenue';
import { ownerOperationsService } from '../../../services/ownerOperationsService';
import styles from './OwnerSubFeature.module.css';

const formatVnd = (n: number) => `${new Intl.NumberFormat('vi-VN').format(n)} đ`;

export default function OwnerAnalyticsPage() {
  const { venueId } = useActiveOwnerVenue();

  const { data: analytics, isLoading } = useQuery({
    queryKey: ['owner', 'analytics', venueId],
    queryFn: () => ownerOperationsService.getAnalytics(venueId),
    enabled: Boolean(venueId),
  });

  return (
    <OwnerLayout title="Doanh thu & Lợi nhuận" showSystemHeader={true}>
      <div className={styles.wrapper}>
        {isLoading || !analytics ? (
          <div className={styles.card}>
            <div className={styles.emptyState}>Đang tải báo cáo 30 ngày gần nhất...</div>
          </div>
        ) : (
          <>
            <div className={styles.grid2}>
              <div className={styles.statCard}>
                <div className={styles.statLabel}>Tổng doanh thu (30 ngày)</div>
                <div className={styles.statValueGreen}>{formatVnd(analytics.totalRevenue)}</div>
              </div>
              <div className={styles.statCard}>
                <div className={styles.statLabel}>Lợi nhuận ước tính</div>
                <div className={styles.statValue}>{formatVnd(analytics.estimatedProfit)}</div>
              </div>
              <div className={styles.statCard}>
                <div className={styles.statLabel}>Doanh thu Đặt sân ({analytics.totalBookings} đơn)</div>
                <div className={styles.statValue}>{formatVnd(analytics.bookingRevenue)}</div>
              </div>
              <div className={styles.statCard}>
                <div className={styles.statLabel}>Doanh thu POS ({analytics.totalPosOrders} đơn)</div>
                <div className={styles.statValue}>{formatVnd(analytics.posRevenue)}</div>
              </div>
              <div className={styles.statCard}>
                <div className={styles.statLabel}>Hợp đồng tháng đã thu</div>
                <div className={styles.statValue}>{formatVnd(analytics.monthlyContractRevenue)}</div>
              </div>
              <div className={styles.statCard}>
                <div className={styles.statLabel}>Giá vốn hàng bán POS</div>
                <div className={styles.statValue}>{formatVnd(analytics.posCost)}</div>
              </div>
            </div>

            <div className={styles.card}>
              <h3 className={styles.sectionTitle}>
                <TrendingUp size={18} /> Chi tiết doanh thu theo ngày (7 ngày gần nhất)
              </h3>
              <div className={styles.list}>
                {analytics.dailySeries.slice(-7).reverse().map((day) => (
                  <div key={day.date} className={styles.rowItem}>
                    <div>
                      <div className={styles.itemTitle}>{day.date}</div>
                      <div className={styles.itemMeta}>{day.bookingsCount} đơn đặt sân</div>
                    </div>
                    <div className={styles.itemTitle}>{formatVnd(day.bookingRevenue + day.posRevenue)}</div>
                  </div>
                ))}
              </div>
            </div>
          </>
        )}
      </div>
    </OwnerLayout>
  );
}
