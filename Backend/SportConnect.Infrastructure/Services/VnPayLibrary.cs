using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace SportConnect.Infrastructure.Services;

public class VnPayLibrary
{
    private readonly SortedList<string, string> _requestData = new SortedList<string, string>(new VnPayCompare());
    private readonly SortedList<string, string> _responseData = new SortedList<string, string>(new VnPayCompare());

    public void AddRequestData(string key, string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _requestData[key] = value;
        }
    }

    public void AddResponseData(string key, string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _responseData[key] = value;
        }
    }

    public string GetResponseData(string key)
    {
        return _responseData.TryGetValue(key, out var val) ? val : string.Empty;
    }

    public string CreateRequestUrl(string baseUrl, string vnpHashSecret)
    {
        var queryString = new StringBuilder();
        foreach (var kv in _requestData)
        {
            if (string.IsNullOrEmpty(kv.Value)) continue;
            queryString.Append(WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value) + "&");
        }

        var encodedQuery = queryString.ToString();
        var signData = encodedQuery.Length > 0 ? encodedQuery[..^1] : string.Empty;
        var secureHash = HmacSha512(vnpHashSecret, signData);
        return $"{baseUrl}?{encodedQuery}vnp_SecureHash={secureHash}";
    }

    public bool ValidateSignature(string inputHash, string secretKey)
    {
        if (string.IsNullOrWhiteSpace(inputHash) || string.IsNullOrWhiteSpace(secretKey))
            return false;

        var rawData = string.Join("&", _responseData
            .Where(kv =>
                !string.IsNullOrEmpty(kv.Value) &&
                !kv.Key.Equals("vnp_SecureHash", StringComparison.OrdinalIgnoreCase) &&
                !kv.Key.Equals("vnp_SecureHashType", StringComparison.OrdinalIgnoreCase))
            .Select(kv => WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value)));

        var checkHash = HmacSha512(secretKey, rawData);
        var checkBytes = Encoding.UTF8.GetBytes(checkHash.ToLowerInvariant());
        var inputBytes = Encoding.UTF8.GetBytes(inputHash.Trim().ToLowerInvariant());

        return checkBytes.Length == inputBytes.Length &&
               CryptographicOperations.FixedTimeEquals(checkBytes, inputBytes);
    }

    public static string HmacSha512(string key, string inputData)
    {
        var keyBytes = Encoding.UTF8.GetBytes(key);
        var inputBytes = Encoding.UTF8.GetBytes(inputData);
        using var hmac = new HMACSHA512(keyBytes);
        var hashValue = hmac.ComputeHash(inputBytes);
        return string.Concat(hashValue.Select(b => b.ToString("x2")));
    }
}

public class VnPayCompare : IComparer<string>
{
    public int Compare(string? x, string? y)
    {
        if (x == y) return 0;
        if (x == null) return -1;
        if (y == null) return 1;
        var vnpCompare = CompareInfo.GetCompareInfo("en-US");
        return vnpCompare.Compare(x, y, CompareOptions.Ordinal);
    }
}
