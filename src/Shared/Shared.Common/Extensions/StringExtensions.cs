using System.Text;

namespace Shared.Common.Extensions;

public static class StringExtensions
{
    public static bool IsNullOrWhiteSpace(this string? value)
        => string.IsNullOrWhiteSpace(value);

    public static string ToSha256(this string value)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(value));
        return Convert.ToBase64String(bytes);
    }
}

public static class DateTimeExtensions
{
    public static DateTime ToUniversalTime(this DateTime dateTime)
        => dateTime.ToUniversalTime();

    public static string ToIsoString(this DateTime dateTime)
        => dateTime.ToUniversalTime().ToString("o");
}

public static class GuidExtensions
{
    public static bool IsEmpty(this Guid guid)
        => guid == Guid.Empty;
}