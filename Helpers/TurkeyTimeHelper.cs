using System.Globalization;

namespace BatchBuy.Helpers;

public static class TurkeyTimeHelper
{
    public static readonly CultureInfo TurkishCulture = new("tr-TR");

    private static readonly Lazy<TimeZoneInfo> IstanbulZoneLazy = new(() =>
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");
        }
    });

    public static TimeZoneInfo IstanbulTimeZone => IstanbulZoneLazy.Value;

    public static DateTime UtcToIstanbul(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, IstanbulTimeZone);
    }

    public static DateTime IstanbulToUtc(DateTime istanbulDateTime)
    {
        var unspecified = DateTime.SpecifyKind(istanbulDateTime, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, IstanbulTimeZone);
    }

    public static string FormatIstanbulDateTime(DateTime utcDateTime)
        => UtcToIstanbul(utcDateTime).ToString("dd.MM.yyyy HH:mm", TurkishCulture);

    public static string FormatIstanbulDate(DateTime utcDateTime)
        => UtcToIstanbul(utcDateTime).ToString("dd.MM.yyyy", TurkishCulture);

    public static DateTime NowIstanbul() => UtcToIstanbul(DateTime.UtcNow);
}
