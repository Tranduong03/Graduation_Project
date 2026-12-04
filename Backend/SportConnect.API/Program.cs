using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.Application.Interfaces;
using SportConnect.Application.Options;
using SportConnect.Application.Services;
using SportConnect.Application.Services.Owner;
using SportConnect.Application.Services.Scoring;
using SportConnect.Infrastructure.Services;
using SportConnect.Infrastructure.Persistence.Repositories;
using System.Text;
using Microsoft.OpenApi.Models;
using SportConnect.API.Middleware;
using SportConnect.API.Services;
using SportConnect.API.Hubs;
using SportConnect.API.Seeders;
using System.IO;

// Load env configuration from .env file
var currentDirectory = Directory.GetCurrentDirectory();
var envFilePath = Path.Combine(currentDirectory, ".env");
if (!File.Exists(envFilePath))
{
    var parentDirectory = Directory.GetParent(currentDirectory)?.FullName;
    if (parentDirectory != null)
    {
        envFilePath = Path.Combine(parentDirectory, ".env");
    }
}

if (File.Exists(envFilePath))
{
    foreach (var line in File.ReadAllLines(envFilePath))
    {
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            continue;

        var parts = line.Split('=', 2);
        if (parts.Length == 2)
        {
            var key = parts[0].Trim();
            var val = parts[1].Trim().Trim('"').Trim('\'');
            Environment.SetEnvironmentVariable(key, val);
        }
    }
}

var builder = WebApplication.CreateBuilder(args);

// ==================== SERVICES ====================

// Options
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection(EmailSettings.SectionName));
builder.Services.Configure<VnPaySettings>(builder.Configuration.GetSection(VnPaySettings.SectionName));
builder.Services.Configure<AdminSettings>(builder.Configuration.GetSection(AdminSettings.SectionName));

// Localization
builder.Services.AddSingleton<ILocalizationService>(_ =>
    new JsonLocalizationService(Path.Combine(builder.Environment.ContentRootPath, "Localization", "messages.json")));

// Database
builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories & UnitOfWork
builder.Services.AddScoped(typeof(IReadRepository<>), typeof(ReadWriteRepository<>));
builder.Services.AddScoped(typeof(IWriteRepository<>), typeof(ReadWriteRepository<>));
builder.Services.AddScoped(typeof(IKeyedRepository<,>), typeof(GenericRepository<,>));
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IFavoriteVenueRepository, FavoriteVenueRepository>();

// Application Services
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddHttpClient<IExternalAuthProvider, GoogleAuthProvider>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IOwnerOnboardingService, OwnerOnboardingService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IVenueManagementService, VenueManagementService>();
builder.Services.AddScoped<IVenueImageService, VenueImageService>();
builder.Services.AddScoped<ICourtManagementService, CourtManagementService>();
builder.Services.AddScoped<IVenuePricingService, VenuePricingService>();
builder.Services.AddScoped<IPublicVenueService, PublicVenueService>();
builder.Services.AddScoped<IPricingRuleSelector, PricingRuleSelector>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IOwnerBookingService, OwnerBookingService>();
builder.Services.AddScoped<ISportCategoryService, SportCategoryService>();
builder.Services.AddScoped<IMatchGuestService, MatchGuestService>();
builder.Services.AddScoped<IMatchService, MatchService>();
builder.Services.AddScoped<ITeamService, TeamService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IMatchScoringRule, MatchSportScoringRule>();
builder.Services.AddScoped<IMatchScoringRule, MatchSkillScoringRule>();
builder.Services.AddScoped<IMatchScoringRule, MatchLocationScoringRule>();
builder.Services.AddScoped<IMatchScoringRule, MatchHostTrustScoringRule>();
builder.Services.AddScoped<ITeamScoringRule, TeamSportScoringRule>();
builder.Services.AddScoped<ITeamScoringRule, TeamSkillScoringRule>();
builder.Services.AddScoped<ITeamScoringRule, TeamLocationScoringRule>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<IClientInfoProvider, HttpClientInfoProvider>();
builder.Services.AddScoped<IStaffPermissionService, StaffPermissionService>();
builder.Services.AddScoped<IActivityLogService, ActivityLogService>();
builder.Services.AddScoped<IPaymentGateway, VnPayPaymentGateway>();
builder.Services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();
builder.Services.AddScoped<IPaymentOrderHandler, BookingPaymentOrderHandler>();
builder.Services.AddScoped<IPaymentOrderHandlerFactory, PaymentOrderHandlerFactory>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IFavoriteVenueService, FavoriteVenueService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddSingleton<INotificationPublisher, SignalRNotificationPublisher>();
builder.Services.AddHttpContextAccessor();

// SignalR
builder.Services.AddSignalR();

// Controllers & Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Input JWT token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!))
    };

    // SignalR gửi token qua query string thay vì header Authorization
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// CORS — cho phép Frontend gọi API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy
            .WithOrigins(
                "http://localhost:5173",   // Vite dev server
                "http://localhost:3000",   // CRA dev server (dự phòng)
                "https://sportconnect.vercel.app" // Production domain (cập nhật sau)
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

// ==================== BUILD ====================
var app = builder.Build();

// ==================== MIDDLEWARE ====================

// 1. Global Exception Handler — phải là ĐẦUTIÊN để bắt tất cả exception
app.UseMiddleware<GlobalExceptionMiddleware>();

// 2. Swagger (chỉ development)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 3. CORS — phải trước Authentication
app.UseCors("AllowFrontend");

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication(); // ← phải trước UseAuthorization
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notification");

// ==================== RUN ====================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var adminOptions = services.GetRequiredService<IOptions<AdminSettings>>();
        await AdminSeeder.SeedAsync(services, adminOptions);

        if (adminOptions.Value.RunAvatarMigration)
        {
            var db = services.GetRequiredService<MyDbContext>();
            var logger = services.GetRequiredService<ILogger<Program>>();
            await UserAvatarMigrationTask.MigrateAsync(db, logger);
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred during database seeding.");
    }
}

app.Run();