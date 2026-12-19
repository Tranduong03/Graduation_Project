using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SportConnect.API.Extensions;
using SportConnect.API.Hubs;
using SportConnect.API.Middleware;
using SportConnect.API.Seeders;
using SportConnect.Application.Options;
using SportConnect.Infrastructure.Persistence.Context;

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

// Database
builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Options, Localization, Repositories, Services & SignalR
builder.Services.AddSportConnectServices(
    builder.Configuration,
    Path.Combine(builder.Environment.ContentRootPath, "Localization", "messages.json"));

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

// CORS — đọc danh sách origin từ CorsSettings (appsettings.json) và biến môi trường (.env)
var corsSettings = builder.Configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
var allowedCorsOrigins = corsSettings.ResolveAllowedOrigins(
    builder.Configuration["CORS_ALLOWED_ORIGINS"],
    builder.Configuration[$"{CorsSettings.SectionName}:AllowedOrigins"]);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (allowedCorsOrigins.Length > 0)
        {
            policy
                .WithOrigins(allowedCorsOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
    });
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

// 3. CORS — phải trước Authentication & RateLimiter
app.UseCors("AllowFrontend");

app.UseRateLimiter();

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