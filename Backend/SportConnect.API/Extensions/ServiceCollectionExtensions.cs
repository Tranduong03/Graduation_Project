using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using SportConnect.API.Services;
using SportConnect.Application.Options;
using SportConnect.Application.Services.Owner;
using SportConnect.Application.Services.Scoring;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Admin;
using SportConnect.Application.Services.Auth;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Matches;
using SportConnect.Application.Services.Public;
using SportConnect.Application.Services.Recommendation;
using SportConnect.Application.Services.Teams;
using SportConnect.Application.Services.Users;

namespace SportConnect.API.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Đăng ký toàn bộ Options, Localization, Repositories, Services và SignalR cho SportConnect.
    /// Được dùng chung giữa Program.cs và DI smoke test để kiểm chứng toàn bộ đồ thị phụ thuộc.
    /// </summary>
    public static IServiceCollection AddSportConnectServices(
        this IServiceCollection services,
        IConfiguration configuration,
        string localizationFilePath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(localizationFilePath);

        // Options
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.Configure<AdminSettings>(configuration.GetSection(AdminSettings.SectionName));
        services.Configure<CorsSettings>(configuration.GetSection(CorsSettings.SectionName));
        services.Configure<CloudinarySettings>(configuration.GetSection(CloudinarySettings.SectionName));
        services.Configure<BookingHoldSettings>(configuration.GetSection(BookingHoldSettings.SectionName));

        // Localization
        services.AddSingleton<ILocalizationService>(_ => new JsonLocalizationService(localizationFilePath));

        // Repositories & UnitOfWork
        services.AddScoped(typeof(IReadRepository<>), typeof(ReadOnlyRepository<>));
        services.AddScoped(typeof(IWriteRepository<>), typeof(ReadWriteRepository<>));
        services.AddScoped(typeof(IKeyedRepository<,>), typeof(GenericRepository<,>));
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAdminRepository, AdminRepository>();
        services.AddScoped<IFavoriteVenueRepository, FavoriteVenueRepository>();

        // Application & Infrastructure Services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddHttpClient<IExternalAuthProvider, GoogleAuthProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddHttpClient<IMediaStorageService, CloudinaryMediaStorageService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IOwnerOnboardingService, OwnerOnboardingService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IVenueReportService, VenueReportService>();
        services.AddScoped<IAdminModerationService, AdminModerationService>();
        services.AddScoped<IVenueManagementService, VenueManagementService>();
        services.AddScoped<IVenueImageService, VenueImageService>();
        services.AddScoped<ICourtManagementService, CourtManagementService>();
        services.AddScoped<ICourtBlockService, CourtBlockService>();
        services.AddScoped<IVenuePricingService, VenuePricingService>();
        services.AddScoped<IPublicVenueService, PublicVenueService>();
        services.AddScoped<IPricingRuleSelector, PricingRuleSelector>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IPhoneBookingLinker, PhoneBookingLinker>();
        services.AddScoped<IBookingCancellationSyncService, BookingCancellationSyncService>();
        services.AddScoped<ISlotHoldService, SlotHoldService>();
        services.AddScoped<IOwnerBookingService, OwnerBookingService>();
        services.AddScoped<IOwnerOperationsService, OwnerOperationsService>();
        services.AddScoped<ISportCategoryService, SportCategoryService>();
        services.AddScoped<IMatchGuestService, MatchGuestService>();
        services.AddScoped<IMatchAutoApprovalEvaluator, MatchAutoApprovalEvaluator>();
        services.AddScoped<IMatchService, MatchService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IMatchScoringRule, MatchSportScoringRule>();
        services.AddScoped<IMatchScoringRule, MatchSkillScoringRule>();
        services.AddScoped<IMatchScoringRule, MatchLocationScoringRule>();
        services.AddScoped<IMatchScoringRule, MatchHostTrustScoringRule>();
        services.AddScoped<ITeamScoringRule, TeamSportScoringRule>();
        services.AddScoped<ITeamScoringRule, TeamSkillScoringRule>();
        services.AddScoped<ITeamScoringRule, TeamLocationScoringRule>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IClientInfoProvider, HttpClientInfoProvider>();
        services.AddScoped<IActivityLogService, ActivityLogService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IFavoriteVenueService, FavoriteVenueService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddSingleton<INotificationPublisher, SignalRNotificationPublisher>();
        services.AddSingleton<ISlotHoldStore, InMemorySlotHoldStore>();
        services.AddSingleton<IBookingRealtimePublisher, SignalRBookingRealtimePublisher>();
        services.AddHostedService<BookingHoldExpirationWorker>();
        services.AddHttpContextAccessor();

        // SignalR
        services.AddSignalR();

        // Rate Limiting (SEC-06)
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
                var payload = JsonSerializer.Serialize(new
                {
                    isSuccess = false,
                    message = "Quá nhiều yêu cầu. Vui lòng thử lại sau ít phút."
                });
                await context.HttpContext.Response.WriteAsync(payload, cancellationToken);
            };

            options.AddPolicy("auth-strict", httpContext =>
            {
                var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });

            options.AddPolicy("booking-write", httpContext =>
            {
                var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
                var partitionKey = !string.IsNullOrEmpty(userId)
                    ? $"user:{userId}"
                    : $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });
        });

        return services;
    }
}
