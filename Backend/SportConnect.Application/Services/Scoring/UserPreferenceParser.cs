using System.Text.Json;
using SportConnect.Core.Entities;

namespace SportConnect.Application.Services.Scoring;

public static class UserPreferenceParser
{
    public static List<string> ResolveBaseSports(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var sports = ParseJsonList(user.PreferredSports);
        if (!sports.Any() && !string.IsNullOrEmpty(user.SportsLevel))
        {
            var parts = user.SportsLevel.Split('-');
            if (parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]))
            {
                sports.Add(parts[0].Trim());
            }
        }

        return sports;
    }

    public static List<string> ResolveLocations(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var locations = ParseJsonList(user.PreferredLocations);
        if (!locations.Any() && !string.IsNullOrEmpty(user.FavPosition))
        {
            locations.Add(user.FavPosition);
        }

        return locations;
    }

    public static List<string> ParseJsonList(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return new List<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch
        {
            // Fallback nếu dữ liệu cũ lưu dạng chuỗi phân cách bằng dấu phẩy
            return json.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();
        }
    }

    public static string ExtractSkillLevel(string? rawLevel)
    {
        if (string.IsNullOrEmpty(rawLevel))
        {
            return "OPEN";
        }

        var upper = rawLevel.ToUpper();
        if (upper.Contains("BEGINNER") || upper.Contains("CƠ BẢN") || upper.Contains("MỚI CHƠI") || upper.Contains("YẾU"))
        {
            return "BEGINNER";
        }

        if (upper.Contains("INTERMEDIATE") || upper.Contains("TRUNG BÌNH") || upper.Contains("KHÁ"))
        {
            return "INTERMEDIATE";
        }

        if (upper.Contains("ADVANCED") || upper.Contains("NÂNG CAO") || upper.Contains("GIỎI") || upper.Contains("XUẤT SẮC"))
        {
            return "ADVANCED";
        }

        return "OPEN";
    }

    public static string ExtractDistrict(string? address)
    {
        if (string.IsNullOrEmpty(address))
        {
            return string.Empty;
        }

        var parts = address.Split(',');
        if (parts.Length <= 1)
        {
            return string.Empty;
        }

        for (var i = parts.Length - 1; i >= 0; i--)
        {
            var clean = parts[i].Trim();
            if (clean.StartsWith("Quận", StringComparison.OrdinalIgnoreCase) ||
                clean.StartsWith("Q.", StringComparison.OrdinalIgnoreCase) ||
                clean.StartsWith("Huyện", StringComparison.OrdinalIgnoreCase) ||
                clean.StartsWith("Thị xã", StringComparison.OrdinalIgnoreCase))
            {
                return clean;
            }
        }

        return string.Empty;
    }
}
