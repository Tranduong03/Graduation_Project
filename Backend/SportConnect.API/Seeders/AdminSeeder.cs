using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Context;

namespace SportConnect.API.Seeders;

public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IOptions<AdminSettings> adminOptions)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MyDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        var settings = adminOptions.Value;
        var username = string.IsNullOrWhiteSpace(settings.DefaultAdminUsername) ? "admin" : settings.DefaultAdminUsername;
        var email = string.IsNullOrWhiteSpace(settings.DefaultAdminEmail) ? "admin@sportconnect.local" : settings.DefaultAdminEmail;
        var rawPassword = settings.DefaultAdminPassword;
        var hasValidPassword = !string.IsNullOrWhiteSpace(rawPassword) &&
                               !rawPassword.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

        try
        {
            var adminRole = await context.Roles
                .FirstOrDefaultAsync(r => r.RoleName == AppRoles.Admin);

            if (adminRole == null)
            {
                adminRole = new Role
                {
                    RoleName = AppRoles.Admin,
                    Description = "Quản trị viên hệ thống"
                };
                context.Roles.Add(adminRole);
                await context.SaveChangesAsync();
                logger.LogInformation("Đã tạo Role 'Admin'");
            }

            var adminUser = await context.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            if (adminUser == null)
            {
                if (!hasValidPassword)
                {
                    logger.LogWarning("AdminSettings:DefaultAdminPassword chưa được cấu hình hoặc đang dùng giá trị placeholder; bỏ qua tạo tài khoản Admin mặc định.");
                    return;
                }

                adminUser = new User
                {
                    Username = username,
                    Email = email,
                    FullName = "System Administrator",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(rawPassword),
                    Status = true,
                    AvatarUrl = "/icon/avata_boy_1.avif"
                };
                context.Users.Add(adminUser);
                await context.SaveChangesAsync();
                logger.LogInformation("Đã tạo tài khoản Admin: {Username}", username);
            }

            var hasAdminRole = await context.UserRoles
                .AnyAsync(ur => ur.UserId == adminUser.Id && ur.RoleId == adminRole.Id);

            if (!hasAdminRole)
            {
                context.UserRoles.Add(new UserRole
                {
                    UserId = adminUser.Id,
                    RoleId = adminRole.Id
                });
                await context.SaveChangesAsync();
                logger.LogInformation("Đã gán Role 'Admin' cho user '{Username}'", username);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "AdminSeeder thất bại: {Message}", ex.Message);
        }
    }
}
