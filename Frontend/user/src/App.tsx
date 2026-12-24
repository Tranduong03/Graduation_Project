import { BrowserRouter, Routes, Route, useLocation, useNavigationType } from 'react-router-dom';
import { AnimatePresence } from 'framer-motion';
import { type ComponentType, lazy, Suspense, useState, useEffect } from 'react';
import PageTransition from './components/layout/PageTransition';
import BottomNavigation from './components/layout/BottomNavigation';
import GlobalNotification from './components/common/GlobalNotification';
import LoadingOverlay from './components/common/LoadingOverlay';
import Preloader from './components/common/Preloader';
import CreateMatchButton from './components/ui/CreateMatchButton';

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
const VenueDetailPage = lazy(() => import('./pages/home/VenueDetailPage'));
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

function computeTransitionDirection(prevPath: string, currentPath: string, navigationType: string): number {
  const prevIndex = tabRoutes.indexOf(prevPath);
  const nextIndex = tabRoutes.indexOf(currentPath);

  if (navigationType === 'POP') {
    return -1;
  }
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

  return (
    <div style={{ position: 'relative', width: '100%', height: '100%', overflow: 'hidden' }}>
      <AnimatePresence mode="popLayout" initial={false} custom={direction}>
        <Routes location={location} key={location.pathname}>
          {/* Public routes */}
          <Route path="/" element={withTransition(HomePage)} />
          <Route path="/map" element={withTransition(MapPage)} />
          <Route path="/explore" element={withTransition(ExplorePage)} />
          <Route path="/venue/:id" element={withTransition(VenueDetailPage)} />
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
            <Route path="/owner" element={withSuspense(OwnerDashboardPage)} />
            <Route path="/owner/bookings" element={withSuspense(OwnerBookingsPage)} />
            <Route path="/owner/BookingServices" element={withSuspense(OwnerBookingServicesPage)} />
            <Route path="/owner/venues" element={withSuspense(OwnerVenuesPage)} />
            <Route path="/owner/venues/:id" element={withSuspense(OwnerVenueDetailPage)} />
            <Route path="/owner/venues/:id/edit" element={withSuspense(VenuePricePage)} />
            <Route path="/owner/venues/:id/services" element={withSuspense(VenueListCourt)} />
            <Route path="/owner/venues/:id/courts" element={withSuspense(CreateCourtPage)} />
            <Route path="/owner/pos" element={withSuspense(OwnerPosPage)} />
            <Route path="/owner/inventory" element={withSuspense(OwnerInventoryPage)} />
            <Route path="/owner/services" element={withSuspense(OwnerInventoryPage)} />
            <Route path="/owner/analytics" element={withSuspense(OwnerAnalyticsPage)} />
            <Route path="/owner/customers" element={withSuspense(OwnerCustomersPage)} />
            <Route path="/owner/vouchers" element={withSuspense(OwnerVouchersPage)} />
            <Route path="/owner/monthly-bookings" element={withSuspense(OwnerMonthlyBookingsPage)} />
          </Route>

          {/* Catch-all route */}
          <Route path="*" element={withSuspense(NotFoundPage)} />
        </Routes>
      </AnimatePresence>
      {showBottomNav && <BottomNavigation />}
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
