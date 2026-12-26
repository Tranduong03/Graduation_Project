import { Link, useLocation } from 'react-router-dom';
import { Home, Calendar, ClipboardCheck, type LucideIcon } from 'lucide-react';
import { motion, useReducedMotion } from 'framer-motion';
import { useOwnerBookings } from '../../hooks/queries/useBookingQueries';
import './BottomNavOwner.css';

interface OwnerNavItem {
  id: 'home' | 'bookings' | 'services';
  to: string;
  label: string;
  icon: LucideIcon;
  matchPath: (pathname: string) => boolean;
}

const OWNER_HOME_SUBPATHS = [
  '/owner/pos',
  '/owner/inventory',
  '/owner/services',
  '/owner/analytics',
  '/owner/customers',
  '/owner/vouchers',
  '/owner/monthly-bookings',
  '/owner/venues',
];

const OWNER_NAV_ITEMS: OwnerNavItem[] = [
  {
    id: 'home',
    to: '/owner',
    label: 'Trang chủ',
    icon: Home,
    matchPath: (pathname) =>
      pathname === '/owner' || OWNER_HOME_SUBPATHS.some((path) => pathname.startsWith(path)),
  },
  {
    id: 'bookings',
    to: '/owner/bookings',
    label: 'Lịch đặt',
    icon: Calendar,
    matchPath: (pathname) => pathname === '/owner/bookings',
  },
  {
    id: 'services',
    to: '/owner/BookingServices',
    label: 'Dịch vụ',
    icon: ClipboardCheck,
    matchPath: (pathname) => pathname === '/owner/BookingServices',
  },
];

export default function BottomNavOwner() {
  const location = useLocation();
  const prefersReducedMotion = useReducedMotion();

  // Get pending count for badge
  const { data: bookingsData } = useOwnerBookings();
  const pendingCount = (bookingsData ?? []).filter((b) => b.status === 'PENDING').length;

  const indicatorTransition = prefersReducedMotion
    ? { duration: 0 }
    : { type: 'spring' as const, stiffness: 420, damping: 32, mass: 0.8 };

  const iconTransition = prefersReducedMotion
    ? { duration: 0 }
    : { type: 'spring' as const, stiffness: 480, damping: 26 };

  return (
    <nav className="owner-mobile-bottom-nav" aria-label="Điều hướng chủ sân">
      {OWNER_NAV_ITEMS.map((item) => {
        const isActive = item.matchPath(location.pathname);
        const Icon = item.icon;
        const showBadge = item.id === 'services' && pendingCount > 0;

        return (
          <Link
            key={item.id}
            to={item.to}
            aria-current={isActive ? 'page' : undefined}
            className={`owner-bottom-nav-item ${isActive ? 'active' : ''}`}
          >
            {isActive && (
              <>
                <motion.span
                  layoutId="ownerBottomNavIndicator"
                  className="owner-nav-top-indicator"
                  transition={indicatorTransition}
                />
                <motion.span
                  layoutId="ownerBottomNavPill"
                  className="owner-nav-active-pill"
                  transition={indicatorTransition}
                />
              </>
            )}

            <motion.div
              className="owner-bottom-nav-inner"
              whileTap={prefersReducedMotion ? undefined : { scale: 0.92 }}
              transition={iconTransition}
            >
              <motion.span
                className="owner-nav-icon-wrap"
                animate={
                  prefersReducedMotion
                    ? undefined
                    : {
                        y: isActive ? -2 : 0,
                        scale: isActive ? 1.08 : 1,
                      }
                }
                transition={iconTransition}
              >
                <Icon size={26} strokeWidth={isActive ? 2.2 : 1.8} />
                {showBadge && <span className="owner-nav-badge">{pendingCount}</span>}
              </motion.span>
              <span className="owner-nav-label">{item.label}</span>
            </motion.div>
          </Link>
        );
      })}
    </nav>
  );
}
