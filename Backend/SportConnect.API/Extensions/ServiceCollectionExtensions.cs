using SportConnect.API.Services;
using SportConnect.Application.Interfaces;
using SportConnect.Application.Options;
using SportConnect.Application.Services;
using SportConnect.Application.Services.Owner;
using SportConnect.Application.Services.Scoring;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;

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
        services.Configure<VnPaySettings>(configuration.GetSection(VnPaySettings.SectionName));
        services.Configure<AdminSettings>(configuration.GetSection(AdminSettings.SectionName));

        // Localization
        services.AddSingleton<ILocalizationService>(_ => new JsonLocalizationService(localizationFilePath));

        // Repositories & UnitOfWork
        services.AddScoped(typeof(IReadRepository<>), typeof(ReadWriteRepository<>));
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
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IOwnerOnboardingService, OwnerOnboardingService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IVenueManagementService, VenueManagementService>();
        services.AddScoped<IVenueImageService, VenueImageService>();
        services.AddScoped<ICourtManagementService, CourtManagementService>();
        services.AddScoped<IVenuePricingService, VenuePricingService>();
        services.AddScoped<IPublicVenueService, PublicVenueService>();
        services.AddScoped<IPricingRuleSelector, PricingRuleSelector>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IOwnerBookingService, OwnerBookingService>();
        services.AddScoped<ISportCategoryService, SportCategoryService>();
        services.AddScoped<IMatchGuestService, MatchGuestService>();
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
        services.AddScoped<IStaffPermissionService, StaffPermissionService>();
        services.AddScoped<IActivityLogService, ActivityLogService>();
        services.AddScoped<IPaymentGateway, VnPayPaymentGateway>();
        services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();
        services.AddScoped<IPaymentOrderHandler, BookingPaymentOrderHandler>();
        services.AddScoped<IPaymentOrderHandlerFactory, PaymentOrderHandlerFactory>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IFavoriteVenueService, FavoriteVenueService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddSingleton<INotificationPublisher, SignalRNotificationPublisher>();
        services.AddHttpContextAccessor();

        // SignalR
        services.AddSignalR();

        return services;
    }
}
