namespace tikibprecord.Core.Application.Records;

/// <summary>목록·통계 기간 필터</summary>
public enum RecordPeriod
{
    Days7,
    Days30,
    Days90,
    All,
    Custom,
}

public static class PeriodRange
{
    /// <summary>
    /// 기간을 [From, To] 포함 범위로 바꾼다. 최근 N일은 오늘을 포함한 N일 (00:00:00 ~ 오늘 23:59:59).
    /// 전체는 (null, null). 직접 지정은 날짜 단위로 처리하며 순서가 바뀌어 있으면 바로잡는다.
    /// </summary>
    public static (DateTime? From, DateTime? To) Resolve(
        RecordPeriod period, DateTime today, DateTime? customFrom = null, DateTime? customTo = null)
    {
        var endOfToday = today.Date.AddDays(1).AddSeconds(-1);
        return period switch
        {
            RecordPeriod.Days7 => (today.Date.AddDays(-6), endOfToday),
            RecordPeriod.Days30 => (today.Date.AddDays(-29), endOfToday),
            RecordPeriod.Days90 => (today.Date.AddDays(-89), endOfToday),
            RecordPeriod.All => (null, null),
            RecordPeriod.Custom => ResolveCustom(customFrom, customTo),
            _ => throw new ArgumentOutOfRangeException(nameof(period)),
        };
    }

    public static string ToLabel(this RecordPeriod period) => period switch
    {
        RecordPeriod.Days7 => "7일",
        RecordPeriod.Days30 => "30일",
        RecordPeriod.Days90 => "90일",
        RecordPeriod.All => "전체",
        RecordPeriod.Custom => "직접",
        _ => throw new ArgumentOutOfRangeException(nameof(period)),
    };

    private static (DateTime? From, DateTime? To) ResolveCustom(DateTime? from, DateTime? to)
    {
        if (from is { } f && to is { } t && f.Date > t.Date)
        {
            (from, to) = (to, from);
        }
        return (from?.Date, to?.Date.AddDays(1).AddSeconds(-1));
    }
}
