import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Users } from 'lucide-react';
import OwnerLayout from '../OwnerLayout';
import { useActiveOwnerVenue } from '../../../hooks/useActiveOwnerVenue';
import { ownerOperationsService } from '../../../services/ownerOperationsService';
import styles from './OwnerSubFeature.module.css';

const formatVnd = (n: number) => `${new Intl.NumberFormat('vi-VN').format(n)} đ`;

export default function OwnerCustomersPage() {
  const { venueId } = useActiveOwnerVenue();
  const [search, setSearch] = useState('');

  const { data: customers = [], isLoading } = useQuery({
    queryKey: ['owner', 'customers', venueId, search],
    queryFn: () => ownerOperationsService.getCustomers(venueId, search.trim() || undefined),
    enabled: Boolean(venueId),
  });

  return (
    <OwnerLayout title="Quản lý Khách hàng" showSystemHeader={true}>
      <div className={styles.wrapper}>
        <div className={styles.card}>
          <input
            className={styles.input}
            placeholder="Tìm khách hàng theo tên hoặc số điện thoại..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        <div className={styles.card}>
          <h3 className={styles.sectionTitle}>
            <Users size={18} /> Danh sách khách hàng ({customers.length})
          </h3>
          {isLoading ? (
            <div className={styles.emptyState}>Đang tải danh sách khách hàng...</div>
          ) : customers.length === 0 ? (
            <div className={styles.emptyState}>Chưa có khách hàng nào đặt sân tại cơ sở này.</div>
          ) : (
            <div className={styles.list}>
              {customers.map((c, idx) => (
                <div key={c.userId ?? `${c.phone}-${idx}`} className={styles.rowItem}>
                  <div>
                    <div className={styles.itemTitle}>
                      {c.name} <span className={styles.badgeActive}>{c.tier}</span>{' '}
                      <span className={c.isLinkedAccount ? styles.badgeActive : styles.badgeWarn}>
                        {c.isLinkedAccount ? 'Đã liên kết TK' : 'Khách vãng lai'}
                      </span>
                    </div>
                    <div className={styles.itemMeta}>
                      SĐT: {c.phone} • {c.totalBookings} lần đặt
                    </div>
                  </div>
                  <div className={styles.itemTitle}>{formatVnd(c.totalSpend)}</div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </OwnerLayout>
  );
}
