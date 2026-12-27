namespace SportConnect.Core.Constants;

public static class ErrorCodes
{
    // Common
    public const string CommonUnauthorized = "COMMON_UNAUTHORIZED";
    public const string CommonSystemError = "COMMON_SYSTEM_ERROR";

    // Auth
    public const string AuthInvalidCredentials = "AUTH_INVALID_CREDENTIALS";
    public const string AuthAccountLocked = "AUTH_ACCOUNT_LOCKED";
    public const string AuthNoValidPassword = "AUTH_NO_VALID_PASSWORD";
    public const string AuthGoogleLoginRequired = "AUTH_GOOGLE_LOGIN_REQUIRED";
    public const string AuthAdminForbidden = "AUTH_ADMIN_FORBIDDEN";
    public const string AuthEmailOrPhoneRequired = "AUTH_EMAIL_OR_PHONE_REQUIRED";
    public const string AuthProvideEmailOrPhone = "AUTH_PROVIDE_EMAIL_OR_PHONE";
    public const string AuthDuplicateAccount = "AUTH_DUPLICATE_ACCOUNT";
    public const string AuthIncorrectOldPassword = "AUTH_INCORRECT_OLD_PASSWORD";
    public const string AuthPasswordMinLength = "AUTH_PASSWORD_MIN_LENGTH";
    public const string AuthEmailRequired = "AUTH_EMAIL_REQUIRED";
    public const string AuthInvalidOrExpiredOtp = "AUTH_INVALID_OR_EXPIRED_OTP";
    public const string AuthEmailNotFound = "AUTH_EMAIL_NOT_FOUND";
    public const string AuthPhoneNotFound = "AUTH_PHONE_NOT_FOUND";
    public const string AuthUserNotFound = "AUTH_USER_NOT_FOUND";
    public const string AuthInvalidGoogleToken = "AUTH_INVALID_GOOGLE_TOKEN";
    public const string AuthGoogleEmailMissing = "AUTH_GOOGLE_EMAIL_MISSING";
    public const string AuthGoogleAccountMismatch = "AUTH_GOOGLE_ACCOUNT_MISMATCH";
    public const string AuthInvalidToken = "AUTH_INVALID_TOKEN";
    public const string AuthInvalidRefreshToken = "AUTH_INVALID_REFRESH_TOKEN";
    public const string AuthUnsupportedExternalProvider = "AUTH_UNSUPPORTED_EXTERNAL_PROVIDER";
    public const string AuthPhoneAlreadyInUse = "AUTH_PHONE_ALREADY_IN_USE";

    // Booking
    public const string BookingVenueNotFound = "BOOKING_VENUE_NOT_FOUND";
    public const string BookingCourtNotFound = "BOOKING_COURT_NOT_FOUND";
    public const string BookingInvalidTimeRange = "BOOKING_INVALID_TIME_RANGE";
    public const string BookingPastTime = "BOOKING_PAST_TIME";
    public const string BookingSlotUnavailable = "BOOKING_SLOT_UNAVAILABLE";
    public const string BookingSlotHeldByOther = "BOOKING_SLOT_HELD_BY_OTHER";
    public const string BookingHoldExpired = "BOOKING_HOLD_EXPIRED";
    public const string BookingVenueInactive = "BOOKING_VENUE_INACTIVE";
    public const string BookingCourtUnavailable = "BOOKING_COURT_UNAVAILABLE";
    public const string BookingOutsideOperatingHours = "BOOKING_OUTSIDE_OPERATING_HOURS";
    public const string BookingNotFound = "BOOKING_NOT_FOUND";
    public const string BookingForbidden = "BOOKING_FORBIDDEN";
    public const string BookingCancelUnpaidOnly = "BOOKING_CANCEL_UNPAID_ONLY";
    public const string BookingInvalidStatus = "BOOKING_INVALID_STATUS";
    public const string BookingReceiptRequired = "BOOKING_RECEIPT_REQUIRED";
    public const string BookingReceiptUrlInvalid = "BOOKING_RECEIPT_URL_INVALID";
    public const string BookingCancelReasonRequired = "BOOKING_CANCEL_REASON_REQUIRED";
    public const string BookingOnlineDisabled = "BOOKING_ONLINE_DISABLED";
    public const string BookingSlotBlocked = "BOOKING_SLOT_BLOCKED";
    public const string BookingContactOwnerToCancel = "BOOKING_CONTACT_OWNER_TO_CANCEL";

    // Match
    public const string MatchNotFound = "MATCH_NOT_FOUND";
    public const string MatchBookingNotFound = "MATCH_BOOKING_NOT_FOUND";
    public const string MatchOnlyBookerCanCreate = "MATCH_ONLY_BOOKER_CAN_CREATE";
    public const string MatchAlreadyCreatedForBooking = "MATCH_ALREADY_CREATED_FOR_BOOKING";
    public const string MatchHostCannotJoin = "MATCH_HOST_CANNOT_JOIN";
    public const string MatchNotOpen = "MATCH_NOT_OPEN";
    public const string MatchAlreadyApplied = "MATCH_ALREADY_APPLIED";
    public const string MatchUnauthorized = "MATCH_UNAUTHORIZED";
    public const string MatchRequestNotFound = "MATCH_REQUEST_NOT_FOUND";
    public const string MatchHostCannotLeave = "MATCH_HOST_CANNOT_LEAVE";
    public const string MatchPlayerNotMember = "MATCH_PLAYER_NOT_MEMBER";
    public const string MatchPlayerNotFound = "MATCH_PLAYER_NOT_FOUND";
    public const string MatchOnlyApprovedCheckIn = "MATCH_ONLY_APPROVED_CHECK_IN";
    public const string MatchInvalidAttendanceStatus = "MATCH_INVALID_ATTENDANCE_STATUS";
    public const string MatchCancelled = "MATCH_CANCELLED";
    public const string MatchAlreadyFull = "MATCH_ALREADY_FULL";
    public const string MatchCannotUpdateClosed = "MATCH_CANNOT_UPDATE_CLOSED";
    public const string MatchInvalidMaxPlayers = "MATCH_INVALID_MAX_PLAYERS";
    public const string MatchAlreadyCompleted = "MATCH_ALREADY_COMPLETED";
    public const string MatchCriteriaNotMet = "MATCH_CRITERIA_NOT_MET";
    public const string MatchAttendanceNotAllowed = "MATCH_ATTENDANCE_NOT_ALLOWED";
    public const string MatchCompleteTooEarly = "MATCH_COMPLETE_TOO_EARLY";

    // Owner Venue
    public const string OwnerVenueNotFound = "OWNER_VENUE_NOT_FOUND";
    public const string OwnerVenueUnauthorized = "OWNER_VENUE_UNAUTHORIZED";
    public const string OwnerVenueImageNotFound = "OWNER_VENUE_IMAGE_NOT_FOUND";
    public const string OwnerVenueCourtNotFound = "OWNER_VENUE_COURT_NOT_FOUND";
    public const string OwnerVenueUnsupportedSportType = "OWNER_VENUE_UNSUPPORTED_SPORT_TYPE";
    public const string OwnerVenueInvalidStatusTransition = "OWNER_VENUE_INVALID_STATUS_TRANSITION";
    public const string OwnerVenueSuspended = "OWNER_VENUE_SUSPENDED";
    public const string CourtBlockNotFound = "COURT_BLOCK_NOT_FOUND";
    public const string CourtBlockConflictWithBooking = "COURT_BLOCK_CONFLICT_WITH_BOOKING";

    // Review
    public const string ReviewInvalidRating = "REVIEW_INVALID_RATING";
    public const string ReviewBookingNotFound = "REVIEW_BOOKING_NOT_FOUND";
    public const string ReviewOwnBookingOnly = "REVIEW_OWN_BOOKING_ONLY";
    public const string ReviewConfirmedBookingOnly = "REVIEW_CONFIRMED_BOOKING_ONLY";
    public const string ReviewAlreadyExists = "REVIEW_ALREADY_EXISTS";
    public const string ReviewNotFound = "REVIEW_NOT_FOUND";
    public const string ReviewForbidden = "REVIEW_FORBIDDEN";

    // Team
    public const string TeamCreatorNotFound = "TEAM_CREATOR_NOT_FOUND";
    public const string TeamNotFound = "TEAM_NOT_FOUND";
    public const string TeamCreatorOnlyUpdate = "TEAM_CREATOR_ONLY_UPDATE";
    public const string TeamCreatorOnlyDelete = "TEAM_CREATOR_ONLY_DELETE";
    public const string TeamAlreadyMember = "TEAM_ALREADY_MEMBER";
    public const string TeamRequestPending = "TEAM_REQUEST_PENDING";
    public const string TeamCreatorCannotLeave = "TEAM_CREATOR_CANNOT_LEAVE";
    public const string TeamNotMember = "TEAM_NOT_MEMBER";
    public const string TeamCaptainOnly = "TEAM_CAPTAIN_ONLY";
    public const string TeamMembershipRequestNotFound = "TEAM_MEMBERSHIP_REQUEST_NOT_FOUND";

    // Admin
    public const string AdminRequestNotFound = "ADMIN_REQUEST_NOT_FOUND";
    public const string AdminOwnerProfileNotFound = "ADMIN_OWNER_PROFILE_NOT_FOUND";
    public const string AdminRejectReasonRequired = "ADMIN_REJECT_REASON_REQUIRED";
    public const string AdminInvalidRole = "ADMIN_INVALID_ROLE";
    public const string AdminVenueNotFound = "ADMIN_VENUE_NOT_FOUND";
    public const string AdminVenueInvalidStatusTransition = "ADMIN_VENUE_INVALID_STATUS_TRANSITION";
    public const string AdminSuspendReasonRequired = "ADMIN_SUSPEND_REASON_REQUIRED";

    // Reports & Feedback
    public const string ReportNotFound = "REPORT_NOT_FOUND";
    public const string ReportDuplicateOpen = "REPORT_DUPLICATE_OPEN";
    public const string ReportBookingRequired = "REPORT_BOOKING_REQUIRED";

    // Payment
    public const string PaymentOrderNotFound = "PAYMENT_ORDER_NOT_FOUND";
    public const string PaymentForbidden = "PAYMENT_FORBIDDEN";
    public const string PaymentInvalidOrderStatus = "PAYMENT_INVALID_ORDER_STATUS";
    public const string PaymentUnsupportedProvider = "PAYMENT_UNSUPPORTED_PROVIDER";
    public const string PaymentUnsupportedServiceType = "PAYMENT_UNSUPPORTED_SERVICE_TYPE";

    // Media
    public const string MediaFileRequired = "MEDIA_FILE_REQUIRED";
    public const string MediaFileTooLarge = "MEDIA_FILE_TOO_LARGE";
    public const string MediaInvalidFileType = "MEDIA_INVALID_FILE_TYPE";
    public const string MediaUploadFailed = "MEDIA_UPLOAD_FAILED";
    public const string MediaNotConfigured = "MEDIA_NOT_CONFIGURED";

    // Owner Operations (Inventory, POS, Voucher, Monthly Contract)
    public const string ProductNotFound = "PRODUCT_NOT_FOUND";
    public const string ProductInsufficientStock = "PRODUCT_INSUFFICIENT_STOCK";
    public const string PosOrderNotFound = "POS_ORDER_NOT_FOUND";
    public const string PosOrderEmpty = "POS_ORDER_EMPTY";
    public const string VoucherNotFound = "VOUCHER_NOT_FOUND";
    public const string VoucherDuplicateCode = "VOUCHER_DUPLICATE_CODE";
    public const string VoucherInvalidOrExpired = "VOUCHER_INVALID_OR_EXPIRED";
    public const string MonthlyContractNotFound = "MONTHLY_CONTRACT_NOT_FOUND";
    public const string MonthlyContractInvalidSchedule = "MONTHLY_CONTRACT_INVALID_SCHEDULE";
    public const string MonthlyContractSlotConflict = "MONTHLY_CONTRACT_SLOT_CONFLICT";
}
