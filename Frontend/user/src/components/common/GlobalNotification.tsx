import { useEffect, useRef, useState } from 'react';
import { AnimatePresence, motion } from 'framer-motion';
import { Bell } from 'lucide-react';
import { useSignalR } from '../../hooks/useSignalR';
import { useQueryClient } from '@tanstack/react-query';
import { queryKeys } from '../../hooks/queryKeys';
import './GlobalNotification.css';

export default function GlobalNotification() {
  const connection = useSignalR();
  const [notification, setNotification] = useState<string | null>(null);
  const timeoutRef = useRef<number | null>(null);
  const queryClient = useQueryClient();

  useEffect(() => {
    if (!connection) return;

    const handleReceive = (message: string) => {
      setNotification(message);
      // Invalidate queries so that badge count and notification list auto-refresh
      queryClient.invalidateQueries({ queryKey: queryKeys.myNotifications });
      queryClient.invalidateQueries({ queryKey: queryKeys.unreadNotificationsCount });
      if (timeoutRef.current !== null) {
        window.clearTimeout(timeoutRef.current);
      }
      timeoutRef.current = window.setTimeout(() => {
        setNotification(null);
        timeoutRef.current = null;
      }, 5000);
    };

    connection.on('ReceiveNotification', handleReceive);

    return () => {
      connection.off('ReceiveNotification', handleReceive);
      if (timeoutRef.current !== null) {
        window.clearTimeout(timeoutRef.current);
        timeoutRef.current = null;
      }
    };
  }, [connection, queryClient]);

  return (
    <div className="global-notification-container">
      <AnimatePresence>
        {notification && (
          <motion.div
            initial={{ opacity: 0, y: -50, scale: 0.9 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: -20, scale: 0.9 }}
            className="global-notification-toast"
          >
            <div className="global-notification-icon-wrapper">
              <Bell size={18} color="#10b981" />
            </div>
            <div className="global-notification-text">
              {notification}
            </div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
}
