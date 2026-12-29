import { BrowserRouter, Routes, Route, useLocation, useNavigationType } from 'react-router-dom';
import { AnimatePresence } from 'framer-motion';
import { type ComponentType, lazy, Suspense, useState, useEffect } from 'react';
import PageTransition from './components/layout/PageTransition';
import BottomNavigation from './components/layout/BottomNavigation';
import BottomNavOwner from './components/layout/BottomNavOwner';
import GlobalNotification from './components/common/GlobalNotification';
import LoadingOverlay from './components/common/LoadingOverlay';
import Preloader from './components/common/Preloader';
import CreateMatchButton from './components/ui/CreateMatchButton';
import { getAccessToken } from './utils/authSession';

// Route Guards (imported statically to avoid authentication validation delays)
import ProtectedRoute from './components/auth/ProtectedRoute';

// Lazy loaded page components
// Auth pages
const LoginPage = lazy(() => import('./pages/auth/LoginPage'));
const RegisterPage = lazy(() => import('./pages/auth/RegisterPage'));
const ForgotPasswordPage = lazy(() => import('./pages/auth/ForgotPasswordPage'));

// User/Profile pages
const AccountPage = lazy(() => import('./pages/profile/AccountPage'));
const HomePage = lazy(() => import('./pages/home/HomePage'));
const MePage = lazy(() => import('./pages/profile/MePage'));
const UserProfile = lazy(() => import('./pages/profile/UserProfile'));
const SettingsPage = lazy(() => import('./pages/profile/SettingsPage'));
const ChangePasswordPage = lazy(() => import('./pages/profile/ChangePasswordPage'));
const MyBookingsPage = lazy(() => import('./pages/profile/MyBookingsPage'));
const UserBookingDetailPage = lazy(() => import('./pages/profile/UserBookingDetailPage'));
const MemberPage = lazy(() => import('./pages/profile/MemberPage'));
const FeedbackPage = lazy(() => import('./pages/profile/FeedbackPage'));
const MyFeedbacksPage = lazy(() => import('./pages/profile/MyFeedbacksPage'));

// Owner pages
const OwnerOnboardingFlow = lazy(() => import('./pages/owner/OwnerOnboardingFlow'));
const OwnerDashboardPage = lazy(() => import('./pages/owner/DashboardPage'));
const OwnerVenuesPage = lazy(() => import('./pages/owner/OwnerVenuesPage'));
const VenuePricePage = lazy(() => import('./pages/owner/VenuePricePage'));
const VenueListCourt = lazy(() => import('./pages/owner/VenueListCourt'));
const OwnerVenueDetailPage = lazy(() => import('./pages/owner/VenueDetailPage'));
const OwnerBookingsPage = lazy(() => import('./pages/owner/BookingsPage'));
const OwnerBookingServicesPage = lazy(() => import('./pages/owner/BookingServicesPage'));
const OwnerPosPage = lazy(() => import('./pages/owner/subfeatures/OwnerPosPage'));
const OwnerInventoryPage = lazy(() => import('./pages/owner/subfeatures/OwnerInventoryPage'));
const OwnerAnalyticsPage = lazy(() => import('./pages/owner/subfeatures/OwnerAnalyticsPage'));
const OwnerCustomersPage = lazy(() => import('./pages/owner/subfeatures/OwnerCustomersPage'));
const OwnerVouchersPage = lazy(() => import('./pages/owner/subfeatures/OwnerVouchersPage'));
const OwnerMonthlyBookingsPage = lazy(() => import('./pages/owner/subfeatures/OwnerMonthlyBookingsPage'));
const CreateCourtPage = lazy(() => import('./pages/owner/CreateCourtPage'));

// General/Home pages
const UserBooking = lazy(() => import('./pages/home/UserBooking'));
const BookingConfirmPage = lazy(() => import('./pages/home/BookingConfirmPage'));
const BookingPaymentPage = lazy(() => import('./pages/home/BookingPaymentPage'));
const MatchListPage = lazy(() => import('./pages/matches/MatchListPage'));
const MatchDetailPage = lazy(() => import('./pages/matches/MatchDetailPage'));
const MapPage = lazy(() => import('./pages/home/MapPage'));
const ExplorePage = lazy(() => import('./pages/home/ExplorePage'));
const NotificationsPage = lazy(() => import('./pages/home/NotificationsPage'));
const CreateMatchPage = lazy(() => import('./pages/matches/CreateMatchPage'));

// Team pages
const TeamListPage = lazy(() => import('./pages/teams/TeamListPage'));
const TeamDetailPage = lazy(() => import('./pages/teams/TeamDetailPage'));

// Error pages
const NotFoundPage = lazy(() => import('./pages/error/NotFoundPage'));

const tabRoutes = ['/', '/map', '/explore', '/matches', '/account', '/me'];
const ownerTabRoutes = ['/owner', '/owner/bookings', '/owner/BookingServices'];
const ownerBottomNavRoutes = [
  '/owner',
  '/owner/bookings',
  '/owner/BookingServices',
  '/owner/venues',
  '/owner/pos',
  '/owner/inventory',
  '/owner/services',
  '/owner/analytics',
  '/owner/customers',
  '/owner/vouchers',
  '/owner/monthly-bookings',
];

function computeTransitionDirection(prevPath: string, currentPath: string, navigationType: string): number {
  if (navigationType === 'POP') {
    return -1;
  }

  const prevOwnerIndex = ownerTabRoutes.indexOf(prevPath);
  const nextOwnerIndex = ownerTabRoutes.indexOf(currentPath);
  if (prevPath.startsWith('/owner') && currentPath.startsWith('/owner')) {
    if (prevOwnerIndex !== -1 && nextOwnerIndex !== -1) {
      return nextOwnerIndex > prevOwnerIndex ? 1 : -1;
    }
    if (prevOwnerIndex === -1 && nextOwnerIndex !== -1) {
      return nextOwnerIndex > 0 ? 1 : -1;
    }
    if (prevOwnerIndex !== -1 && nextOwnerIndex === -1) {
      return 1;
    }
    return currentPath.length < prevPath.length ? -1 : 1;
  }

  const prevIndex = tabRoutes.indexOf(prevPath);
  const nextIndex = tabRoutes.indexOf(currentPath);

  if (prevIndex !== -1 && nextIndex !== -1) {
    return nextIndex > prevIndex ? 1 : -1;
  }
  if (prevIndex === -1 && nextIndex !== -1) {
    return -1;
  }
  if (prevIndex !== -1 && nextIndex === -1) {
    return 1;
  }
  return currentPath.length < prevPath.length ? -1 : 1;
}

function AppRoutes() {
  const location = useLocation();
  const navigationType = useNavigationType();

  const [routeNav, setRouteNav] = useState({ prevPath: location.pathname, direction: 1 });
  if (routeNav.prevPath !== location.pathname) {
    const nextDirection = computeTransitionDirection(routeNav.prevPath, location.pathname, navigationType);
    setRouteNav({ prevPath: location.pathname, direction: nextDirection });
  }

  // Preload transition state for Owner <-> Default App switching
  const isOwner = location.pathname.startsWith('/owner');
  const [prevIsOwner, setPrevIsOwner] = useState(isOwner);
  const [isPreloading, setIsPreloading] = useState(false);
  if (prevIsOwner !== isOwner) {
    setPrevIsOwner(isOwner);
    setIsPreloading(true);
  }

  useEffect(() => {
    if (!isPreloading) return;
    const timer = window.setTimeout(() => {
      setIsPreloading(false);
    }, 2450); // 2450ms to allow Preloader's internal 2s + 0.4s fadeout to complete
    return () => window.clearTimeout(timer);
  }, [isPreloading]);

  const direction = routeNav.direction;

  // Helper bọc Suspense cho các component nạp lazy
  const withSuspense = (Component: ComponentType) => (
    <Suspense fallback={<LoadingOverlay isLoading={true} text="Đang tải trang..." />}>
      <Component />
    </Suspense>
  );

  // Hàm bọc các component với PageTransition và Suspense để chuyển cảnh mượt mà
  const withTransition = (Component: ComponentType) => (
    <PageTransition direction={direction}>
      <Suspense fallback={<LoadingOverlay isLoading={true} text="Đang tải trang..." />}>
        <Component />
      </Suspense>
    </PageTransition>
  );

  // Only show bottom nav on 5 main routes (plus /account as unauthenticated profile root)
  const showBottomNav = ['/', '/map', '/explore', '/matches', '/me', '/account'].includes(location.pathname);
  const showCreateMatchBtn = ['/', '/map', '/explore', '/matches', '/me'].includes(location.pathname);
  const showOwnerBottomNav = Boolean(getAccessToken()) && ownerBottomNavRoutes.includes(location.pathname);

  return (
    <div style={{ position: 'relative', width: '100%', height: '100%', overflow: 'hidden' }}>
      <AnimatePresence mode="popLayout" initial={false} custom={direction}>
        <Routes location={location} key={location.pathname}>
          {/* Public routes */}
          <Route path="/" element={withTransition(HomePage)} />
          <Route path="/map" element={withTransition(MapPage)} />
          <Route path="/explore" element={withTransition(ExplorePage)} />
          <Route path="/UserBooking" element={withTransition(UserBooking)} />
          <Route path="/UserBooking/confirm" element={withTransition(BookingConfirmPage)} />
          <Route path="/booking-payment" element={withTransition(BookingPaymentPage)} />
          <Route path="/booking-payment/:bookingId" element={withTransition(BookingPaymentPage)} />
          <Route path="/matches" element={withTransition(MatchListPage)} />
          <Route path="/matches/:id" element={withTransition(MatchDetailPage)} />
          <Route path="/register" element={withTransition(RegisterPage)} />
          <Route path="/login" element={withTransition(LoginPage)} />
          <Route path="/forgot-password" element={withTransition(ForgotPasswordPage)} />
          <Route path="/account" element={withTransition(AccountPage)} />
          <Route path="/teams" element={withTransition(TeamListPage)} />
          <Route path="/teams/:id" element={withTransition(TeamDetailPage)} />

          {/* User Protected Routes */}
          <Route element={<ProtectedRoute />}>
            <Route path="/me" element={withTransition(MePage)} />
            <Route path="/reservedBooking" element={withTransition(MyBookingsPage)} />
            <Route path="/uBookingDetails" element={withTransition(UserBookingDetailPage)} />
            <Route path="/UserProfile" element={withTransition(UserProfile)} />
            <Route path="/member" element={withTransition(MemberPage)} />
            <Route path="/notifications" element={withTransition(NotificationsPage)} />
            <Route path="/settings" element={withTransition(SettingsPage)} />
            <Route path="/settings/change-password" element={withTransition(ChangePasswordPage)} />
            <Route path="/feedback" element={withTransition(FeedbackPage)} />
            <Route path="/feedback/history" element={withTransition(MyFeedbacksPage)} />
            <Route path="/owner/onboarding" element={withTransition(OwnerOnboardingFlow)} />
            <Route path="/matches/create" element={withTransition(CreateMatchPage)} />
          </Route>

          {/* Owner Only Routes */}
          <Route element={<ProtectedRoute allowedRoles={['Owner', 'Admin']} unauthorizedRedirect="/owner/onboarding" />}>
            <Route path="/owner" element={withTransition(OwnerDashboardPage)} />
            <Route path="/owner/bookings" element={withTransition(OwnerBookingsPage)} />
            <Route path="/owner/BookingServices" element={withTransition(OwnerBookingServicesPage)} />
            <Route path="/owner/venues" element={withTransition(OwnerVenuesPage)} />
            <Route path="/owner/venues/:id" element={withTransition(OwnerVenueDetailPage)} />
            <Route path="/owner/venues/:id/edit" element={withTransition(VenuePricePage)} />
            <Route path="/owner/venues/:id/services" element={withTransition(VenueListCourt)} />
            <Route path="/owner/venues/:id/courts" element={withTransition(CreateCourtPage)} />
            <Route path="/owner/pos" element={withTransition(OwnerPosPage)} />
            <Route path="/owner/inventory" element={withTransition(OwnerInventoryPage)} />
            <Route path="/owner/services" element={withTransition(OwnerInventoryPage)} />
            <Route path="/owner/analytics" element={withTransition(OwnerAnalyticsPage)} />
            <Route path="/owner/customers" element={withTransition(OwnerCustomersPage)} />
            <Route path="/owner/vouchers" element={withTransition(OwnerVouchersPage)} />
            <Route path="/owner/monthly-bookings" element={withTransition(OwnerMonthlyBookingsPage)} />
          </Route>

          {/* Catch-all route */}
          <Route path="*" element={withSuspense(NotFoundPage)} />
        </Routes>
      </AnimatePresence>
      {showBottomNav && <BottomNavigation />}
      {showOwnerBottomNav && <BottomNavOwner />}
      {showCreateMatchBtn && <CreateMatchButton />}
      <GlobalNotification />
      {isPreloading && <Preloader />}
    </div>
  );
}

function App() {
  return (
    <BrowserRouter>
      <AppRoutes />
    </BrowserRouter>
  );
}

export default App;
