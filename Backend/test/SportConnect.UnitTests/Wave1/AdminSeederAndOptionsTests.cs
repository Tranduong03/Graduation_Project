using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SportConnect.API.Seeders;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.Wave1;

public class AdminSeederAndOptionsTests
{
    [Fact]
    public async Task AdminSeeder_SeedsAdminOnlyWithModernAvatarPath_AndDoesNotModifyExistingUsers()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<MyDbContext>(opt => opt.UseInMemoryDatabase(dbName));
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.Configure<AdminSettings>(opt =>
        {
            opt.DefaultAdminUsername = "admin";
            opt.DefaultAdminEmail = "admin@local.test";
            opt.DefaultAdminPassword = "AdminPassword123!";
        });

        await using var provider = services.BuildServiceProvider();
        using (var seedScope = provider.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<MyDbContext>();
            db.Users.Add(new User
            {
                Username = "legacy_user",
                Email = "legacy@test.com",
                AvatarUrl = "/src/assets/icon/avata_boy_1.avif"
            });
            await db.SaveChangesAsync();
        }

        var adminOptions = provider.GetRequiredService<IOptions<AdminSettings>>();
        await AdminSeeder.SeedAsync(provider, adminOptions);
        await AdminSeeder.SeedAsync(provider, adminOptions);

        using var verifyScope = provider.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<MyDbContext>();
        var admins = await verifyDb.Users.Where(u => u.Username == "admin").ToListAsync();
        admins.Should().ContainSingle();
        admins[0].AvatarUrl.Should().Be("/icon/avata_boy_1.avif");
        (await verifyDb.Roles.CountAsync(r => r.RoleName == AppRoles.Admin)).Should().Be(1);
        (await verifyDb.UserRoles.CountAsync(ur => ur.UserId == admins[0].Id)).Should().Be(1);

        // AdminSeeder must NOT have SRP side-effect mutating unrelated users
        var legacy = await verifyDb.Users.SingleAsync(u => u.Username == "legacy_user");
        legacy.AvatarUrl.Should().Be("/src/assets/icon/avata_boy_1.avif");
    }

    [Theory]
    [InlineData("")]
    [InlineData("YOUR_ADMIN_PASSWORD")]
    public async Task AdminSeeder_SkipsDefaultAdminCreation_WhenPasswordIsEmptyOrPlaceholder(string configuredPassword)
    {
        var dbName = Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<MyDbContext>(opt => opt.UseInMemoryDatabase(dbName));
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.Configure<AdminSettings>(opt =>
        {
            opt.DefaultAdminUsername = "admin";
            opt.DefaultAdminEmail = "admin@local.test";
            opt.DefaultAdminPassword = configuredPassword;
        });

        await using var provider = services.BuildServiceProvider();
        await AdminSeeder.SeedAsync(provider, provider.GetRequiredService<IOptions<AdminSettings>>());

        using var verifyScope = provider.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<MyDbContext>();
        (await verifyDb.Users.AnyAsync(u => u.Username == "admin")).Should().BeFalse();
    }

    [Fact]
    public async Task UserAvatarMigrationTask_MigratesLegacyAndEmptyAvatarsIndependently_AndIsIdempotent()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        db.Users.AddRange(
            new User { Username = "u1", Email = "u1@test.com", AvatarUrl = "/src/assets/icon/old.png" },
            new User { Username = "u2", Email = "u2@test.com", AvatarUrl = null },
            new User { Username = "u3", Email = "u3@test.com", AvatarUrl = "https://custom.cdn/avatar.jpg" });
        await db.SaveChangesAsync();

        var migratedCount = await UserAvatarMigrationTask.MigrateAsync(db, NullLogger.Instance);
        var secondRunCount = await UserAvatarMigrationTask.MigrateAsync(db, NullLogger.Instance);

        migratedCount.Should().Be(2);
        secondRunCount.Should().Be(0);
        db.Users.Single(u => u.Username == "u1").AvatarUrl.Should().StartWith("/icon/");
        db.Users.Single(u => u.Username == "u2").AvatarUrl.Should().StartWith("/icon/");
        db.Users.Single(u => u.Username == "u3").AvatarUrl.Should().Be("https://custom.cdn/avatar.jpg");
    }

    [Fact]
    public void OptionsBinding_BindsStronglyTypedSettingsAndSafeDefaults()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{JwtSettings.SectionName}:SecretKey"] = "jwt-secret",
                [$"{JwtSettings.SectionName}:Issuer"] = "SportConnect.API",
                [$"{JwtSettings.SectionName}:Audience"] = "SportConnect.App",
                [$"{JwtSettings.SectionName}:ExpiryMinutes"] = "30",
                [$"{JwtSettings.SectionName}:RefreshTokenExpiryDays"] = "14",
                [$"{EmailSettings.SectionName}:Host"] = "smtp.test.local",
                [$"{EmailSettings.SectionName}:Port"] = "2525",
                [$"{EmailSettings.SectionName}:Username"] = "noreply@test.local",
                [$"{EmailSettings.SectionName}:EnableSsl"] = "false",
                [$"{VnPaySettings.SectionName}:TmnCode"] = "TMN01",
                [$"{VnPaySettings.SectionName}:HashSecret"] = "VNPAY_SECRET",
                [$"{VnPaySettings.SectionName}:BaseUrl"] = "https://pay.test.local",
                [$"{VnPaySettings.SectionName}:ReturnUrl"] = "https://app.test.local/return",
                [$"{AdminSettings.SectionName}:DefaultAdminUsername"] = "rootadmin",
                [$"{AdminSettings.SectionName}:DefaultAdminEmail"] = "root@test.local"
            })
            .Build();

        var services = new ServiceCollection();
        services.Configure<JwtSettings>(config.GetSection(JwtSettings.SectionName));
        services.Configure<EmailSettings>(config.GetSection(EmailSettings.SectionName));
        services.Configure<VnPaySettings>(config.GetSection(VnPaySettings.SectionName));
        services.Configure<AdminSettings>(config.GetSection(AdminSettings.SectionName));

        using var provider = services.BuildServiceProvider();

        var jwt = provider.GetRequiredService<IOptions<JwtSettings>>().Value;
        jwt.SecretKey.Should().Be("jwt-secret");
        jwt.ExpiryMinutes.Should().Be(30);
        jwt.RefreshTokenExpiryDays.Should().Be(14);

        var email = provider.GetRequiredService<IOptions<EmailSettings>>().Value;
        email.Host.Should().Be("smtp.test.local");
        email.Port.Should().Be(2525);
        email.EnableSsl.Should().BeFalse();

        var vnpay = provider.GetRequiredService<IOptions<VnPaySettings>>().Value;
        vnpay.TmnCode.Should().Be("TMN01");
        vnpay.ReturnUrl.Should().Be("https://app.test.local/return");

        var admin = provider.GetRequiredService<IOptions<AdminSettings>>().Value;
        admin.DefaultAdminUsername.Should().Be("rootadmin");
        admin.DefaultAdminPassword.Should().BeEmpty();
        admin.RunAvatarMigration.Should().BeFalse();
    }
}
