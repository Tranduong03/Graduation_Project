using System.Text;

namespace SportConnect.Core.Utilities;

public static class PhoneNormalizer
{
    public static string? Normalize(string? rawPhone)
    {
        if (string.IsNullOrWhiteSpace(rawPhone))
        {
            return null;
        }

        var sb = new StringBuilder(rawPhone.Length);
        foreach (var ch in rawPhone.Trim())
        {
            if (ch is ' ' or '-' or '.' or '(' or ')' or '\t')
            {
                continue;
            }

            sb.Append(ch);
        }

        var cleaned = sb.ToString();
        if (cleaned.Length == 0)
        {
            return null;
        }

        if (cleaned.StartsWith("+84", StringComparison.Ordinal) && cleaned.Length is 12 or 13)
        {
            cleaned = "0" + cleaned[3..];
        }
        else if (cleaned.StartsWith("84", StringComparison.Ordinal) && cleaned.Length is 11 or 12)
        {
            cleaned = "0" + cleaned[2..];
        }

        return cleaned;
    }

    public static bool IsValidVietnamPhone(string? rawPhone)
    {
        var normalized = Normalize(rawPhone);
        if (string.IsNullOrEmpty(normalized))
        {
            return false;
        }

        return normalized.Length == 10 &&
               normalized[0] == '0' &&
               normalized.All(char.IsAsciiDigit);
    }
}
