using System.Globalization;

namespace BpRecord.Core.Common;

/// <summary>DB·백업 공통 일시 형식: 로컬 시각 'yyyy-MM-dd HH:mm:ss' (Rules §4.1)</summary>
public static class DbTime
{
    public const string Format = "yyyy-MM-dd HH:mm:ss";

    public static string ToDb(DateTime value) => value.ToString(Format, CultureInfo.InvariantCulture);

    public static DateTime FromDb(string value) =>
        DateTime.ParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None);

    public static bool TryParse(string? value, out DateTime result) =>
        DateTime.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);

    /// <summary>초 이하를 버린 분 단위 시각 (입력 화면 기본값)</summary>
    public static DateTime TruncateToMinute(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);
}
