export const queryKeys = {
  // Admin queries (kept for shared naming)
  adminStats: ['adminStats'] as const,
  adminUsers: (page: number, search: string) => ['adminUsers', page, search] as const,
  ownerRequests: (status: string) => ['ownerRequests', status] as const,
  ownerRequestDetail: (id: string) => ['ownerRequestDetail', id] as const,

  // Public queries
  publicVenues: (search?: string) => ['publicVenues', search] as const,
  publicVenueDetail: (id: string) => ['publicVenueDetail', id] as const,
  sportCategories: ['sportCategories'] as const,

  // Favorites queries
  favorites: ['favoriteVenues'] as const,

  // Booking queries
  venueAvailabilityAll: ['venueAvailability'] as const,
  venueAvailability: (venueId: string, date: string) => ['venueAvailability', venueId, date] as const,
  myBookings: ['myBookings'] as const,
  ownerBookings: ['ownerBookings'] as const,
  ownerStats: ['ownerStats'] as const,

  // Match queries
  matchesAll: ['matches'] as const,
  matches: (status?: string) => ['matches', status] as const,
  matchDetail: (matchId: string) => ['matchDetail', matchId] as const,

  // Review queries
  reviews: (venueId: string) => ['reviews', venueId] as const,

  // Notification queries
  myNotifications: ['myNotifications'] as const,
  unreadNotificationsCount: ['unreadNotificationsCount'] as const,

  // Owner queries
  onboardingStatus: ['onboardingStatus'] as const,
  ownerVenues: ['ownerVenues'] as const,
  ownerVenueDetail: (venueId: string) => ['ownerVenues', venueId] as const,
  ownerCourts: (venueId: string) => ['ownerCourts', venueId] as const,
  ownerPriceRules: (venueId: string) => ['ownerPriceRules', venueId] as const,
};
