using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SportConnect.API.Controllers;
using SportConnect.API.Extensions;
using SportConnect.API.Hubs;
using SportConnect.API.Middleware;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.UnitTests.Wave4;

public class DependencyInjectionResolutionTests
{
    [Fact]
    public void WebApplicationContainer_ValidatesAndResolvesAllControllersHubsRepositoriesAndServices()
    {
        var localizationPath = Path.Combine(AppContext.BaseDirectory, "Localization", "messages.json");
        File.Exists(localizationPath).Should().BeTrue();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = AppContext.BaseDirectory,
            EnvironmentName = Environments.Development
        });

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = "SuperSecretUnitTestKey_12345678901234567890",
            ["JwtSettings:Issuer"] = "SportConnect.API",
            ["JwtSettings:Audience"] = "SportConnect.App",
            ["JwtSettings:ExpiryMinutes"] = "60",
            ["JwtSettings:RefreshTokenExpiryDays"] = "7",
            ["EmailSettings:Host"] = "smtp.test.local",
            ["EmailSettings:Port"] = "587",
            ["EmailSettings:FromEmail"] = "noreply@test.local",
            ["AdminSettings:DefaultAdminPassword"] = ""
        });

        builder.Services.AddDbContext<MyDbContext>(options =>
            options.UseInMemoryDatabase($"DiSmoke_{Guid.NewGuid()}"));
        builder.Services.AddSportConnectServices(builder.Configuration, localizationPath);
        builder.Services.AddControllers()
            .AddApplicationPart(typeof(AuthController).Assembly)
            .AddControllersAsServices();

        // Development mode tự bật ValidateScopes = true & ValidateOnBuild = true khi Build()
        using var app = builder.Build();
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;

        // 1. Resolve toàn bộ 17 Controllers từ SportConnect.API (bao gồm VenueReportController của V1 Core)
        var controllerTypes = typeof(AuthController).Assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .OrderBy(t => t.Name)
            .ToList();

        controllerTypes.Should().HaveCount(17);
        foreach (var controllerType in controllerTypes)
        {
            sp.GetRequiredService(controllerType).Should().BeOfType(controllerType);
        }

        // 2. Resolve SignalR Hub & GlobalExceptionMiddleware dependencies
        sp.GetRequiredService<ILocalizationService>().Should().NotBeNull();
        ActivatorUtilities.CreateInstance<NotificationHub>(sp).Should().NotBeNull();
        ActivatorUtilities.CreateInstance<GlobalExceptionMiddleware>(sp, new RequestDelegate(_ => Task.CompletedTask)).Should().NotBeNull();

        // 3. Resolve Repositories (T4) & HttpContextAccessor
        sp.GetRequiredService<IHttpContextAccessor>().Should().NotBeNull();
        sp.GetRequiredService<IUnitOfWork>().Should().NotBeNull();
        sp.GetRequiredService<IGenericRepository<User>>().Should().NotBeNull();
        sp.GetRequiredService<IReadRepository<User>>().Should().NotBeNull();
        sp.GetRequiredService<IWriteRepository<User>>().Should().NotBeNull();
        sp.GetRequiredService<IKeyedRepository<User, Guid>>().Should().NotBeNull();
        sp.GetRequiredService<IKeyedRepository<SportCategory, int>>().Should().NotBeNull();
        sp.GetRequiredService<IAdminRepository>().Should().NotBeNull();
        sp.GetRequiredService<IFavoriteVenueRepository>().Should().NotBeNull();

        // 4. Resolve Collaborators & Multi-implementation collections (T2, T3, T5, T6, T7, T8)
        sp.GetServices<IMatchScoringRule>().Should().HaveCount(4);
        sp.GetServices<ITeamScoringRule>().Should().HaveCount(3);
        sp.GetServices<IExternalAuthProvider>().Should().ContainSingle(p => p.ProviderName == "Google");

        var applicationInterfaces = new[]
        {
            typeof(IJwtTokenService),
            typeof(IPasswordResetService),
            typeof(IAuthService),
            typeof(IEmailService),
            typeof(IOwnerOnboardingService),
            typeof(IAdminService),
            typeof(IVenueReportService),
            typeof(IVenueManagementService),
            typeof(IVenueImageService),
            typeof(ICourtManagementService),
            typeof(ICourtBlockService),
            typeof(IVenuePricingService),
            typeof(IPublicVenueService),
            typeof(IPricingRuleSelector),
            typeof(IBookingService),
            typeof(IPhoneBookingLinker),
            typeof(IBookingCancellationSyncService),
            typeof(IOwnerBookingService),
            typeof(ISportCategoryService),
            typeof(IMatchGuestService),
            typeof(IMatchAutoApprovalEvaluator),
            typeof(IMatchService),
            typeof(ITeamService),
            typeof(IUserProfileService),
            typeof(IRecommendationService),
            typeof(IClientInfoProvider),
            typeof(IActivityLogService),
            typeof(INotificationService),
            typeof(IFavoriteVenueService),
            typeof(IReviewService),
            typeof(INotificationPublisher)
        };

        foreach (var serviceType in applicationInterfaces)
        {
            sp.GetRequiredService(serviceType).Should().NotBeNull();
        }
    }

    [Fact]
    public void CleanArchitecture_ApplicationAndControllers_DoNotDependOnDbContextOrRawConfiguration()
    {
        var applicationConstructors = typeof(IAuthService).Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract)
            .SelectMany(t => t.GetConstructors());

        foreach (var ctor in applicationConstructors)
        {
            ctor.GetParameters().Should().NotContain(
                p => p.ParameterType == typeof(MyDbContext) || p.ParameterType == typeof(IConfiguration),
                $"Application type {ctor.DeclaringType?.Name} must depend on abstractions instead of MyDbContext or raw IConfiguration");
        }

        var controllerConstructors = typeof(AuthController).Assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetConstructors());

        foreach (var ctor in controllerConstructors)
        {
            ctor.GetParameters().Should().NotContain(
                p => p.ParameterType == typeof(MyDbContext) || p.ParameterType == typeof(IConfiguration),
                $"Controller {ctor.DeclaringType?.Name} must delegate to services and strongly-typed options");
        }
    }
}
