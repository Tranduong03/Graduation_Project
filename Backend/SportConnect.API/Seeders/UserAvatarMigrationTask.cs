using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportConnect.Infrastructure.Persistence.Context;

namespace SportConnect.API.Seeders;

public static class UserAvatarMigrationTask
{
    private static readonly string[] DefaultAvatars =
    {
        "/icon/avata_boy_1.avif",
        "/icon/avata_boy_2.jpg",
        "/icon/avata_girl_1.jpg",
        "/icon/avata_girl_2.avif"
    };

    public static async Task<int> MigrateAsync(MyDbContext context, ILogger logger)
    {
        var usersWithoutAvatar = await context.Users
            .Where(u => string.IsNullOrEmpty(u.AvatarUrl) || u.AvatarUrl.StartsWith("/src/assets/icon/"))
            .ToListAsync();

        if (!usersWithoutAvatar.Any())
        {
            return 0;
        }

        foreach (var user in usersWithoutAvatar)
        {
            var charSum = 0;
            foreach (var c in (user.Username ?? "a"))
            {
                charSum += c;
            }
            user.AvatarUrl = DefaultAvatars[charSum % DefaultAvatars.Length];
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Đã tự động cập nhật avatar sang đường dẫn tĩnh mới cho {Count} tài khoản", usersWithoutAvatar.Count);
        return usersWithoutAvatar.Count;
    }
}
