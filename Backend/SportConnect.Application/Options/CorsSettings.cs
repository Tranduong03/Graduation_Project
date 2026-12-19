namespace SportConnect.Application.Options;

public class CorsSettings
{
    public const string SectionName = "CorsSettings";

    public string[] AllowedOrigins { get; set; } = [];

    public string[] ResolveAllowedOrigins(params string?[] extraRawOrigins)
    {
        var combined = new List<string>();
        if (AllowedOrigins is { Length: > 0 })
        {
            combined.AddRange(AllowedOrigins);
        }

        if (extraRawOrigins is { Length: > 0 })
        {
            foreach (var raw in extraRawOrigins)
            {
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    combined.Add(raw);
                }
            }
        }

        return combined
            .SelectMany(item => item.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(origin => origin.TrimEnd('/'))
            .Where(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                             (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
