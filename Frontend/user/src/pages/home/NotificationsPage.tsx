import { Bell, CheckCheck, Clock } from 'lucide-react';
import { useMyNotifications } from '../../hooks/queries/useNotificationQueries';
import { useMarkAsRead, useMarkAllAsRead } from '../../hooks/mutations/useNotificationMutations';
import SubPageHeader from '../../components/common/SubPageHeader';
import type { NotificationDto } from '../../types/notification';
import styles from './NotificationsPage.module.css';

export default function NotificationsPage() {
  const { data: response, isLoading } = useMyNotifications();
  const notifications: NotificationDto[] = response ?? [];

  const markAsReadMutation = useMarkAsRead();
  const markAllAsReadMutation = useMarkAllAsRead();

  const formatDate = (dateStr: string) => {
    const date = new Date(dateStr);
    return date.toLocaleString('vi-VN', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  };

  const handleNotificationClick = (id: string, isRead: boolean) => {
    if (!isRead) {
      markAsReadMutation.mutate(id);
    }
  };

  const handleMarkAllAsRead = () => {
    markAllAsReadMutation.mutate();
  };

  const hasUnread = notifications.some((n) => !n.isRead);

  return (
    <div className={styles.page}>
      <SubPageHeader title="Thông báo của tôi" />

      <div className={styles.container}>
        {hasUnread && (
          <div className={styles.toolbar}>
            <button
              type="button"
              onClick={handleMarkAllAsRead}
              disabled={markAllAsReadMutation.isPending}
              className={styles.markAllBtn}
            >
              <CheckCheck size={16} />
              {markAllAsReadMutation.isPending ? 'Đang cập nhật...' : 'Đánh dấu đọc tất cả'}
            </button>
          </div>
        )}

        {isLoading ? (
          <div className={styles.loadingBox}>
            <p className={styles.loadingText}>Đang tải thông báo...</p>
          </div>
        ) : notifications.length === 0 ? (
          <div className={styles.emptyState}>
            <div className={styles.emptyIconWrap}>
              <Bell size={32} color="#94a3b8" />
            </div>
            <h3 className={styles.emptyTitle}>Không có thông báo nào</h3>
            <p className={styles.emptyDesc}>
              Hệ thống sẽ gửi thông báo cho bạn khi có cập nhật mới về đặt lịch, trận đấu hoặc đội nhóm.
            </p>
          </div>
        ) : (
          <div className={styles.list}>
            {notifications.map((item) => (
              <div
                key={item.id}
                role={item.isRead ? undefined : 'button'}
                tabIndex={item.isRead ? undefined : 0}
                onClick={() => handleNotificationClick(item.id, item.isRead)}
                onKeyDown={(e) => {
                  if (!item.isRead && (e.key === 'Enter' || e.key === ' ')) {
                    e.preventDefault();
                    handleNotificationClick(item.id, item.isRead);
                  }
                }}
                className={`${styles.card} ${item.isRead ? styles.cardRead : styles.cardUnread}`}
              >
                <div className={`${styles.iconBox} ${item.isRead ? styles.iconBoxRead : styles.iconBoxUnread}`}>
                  <Bell size={20} color={item.isRead ? '#64748b' : '#16a34a'} />
                </div>

                <div className={styles.cardBody}>
                  <div className={styles.cardHeader}>
                    <h4 className={item.isRead ? styles.titleRead : styles.titleUnread}>{item.title}</h4>
                    {!item.isRead && <span className={styles.unreadDot} />}
                  </div>
                  <p className={item.isRead ? styles.messageRead : styles.messageUnread}>{item.message}</p>
                  <div className={styles.timestamp}>
                    <Clock size={12} />
                    <span>{formatDate(item.createdAt)}</span>
                  </div>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
