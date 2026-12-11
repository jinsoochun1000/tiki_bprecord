namespace tikibprecord.Services;

/// <summary>화면 표시용 날짜·시각 문구 (요일은 한국어 고정)</summary>
public static class DisplayFormat
{
    private static readonly string[] DayNames = ["일", "월", "화", "수", "목", "금", "토"];

    /// <summary>12월 11일 (금)</summary>
    public static string Day(DateTime value) =>
        $"{value.Month}월 {value.Day}일 ({DayNames[(int)value.DayOfWeek]})";

    /// <summary>12/11 (금) — 표처럼 좁은 칸용</summary>
    public static string ShortDay(DateTime value) =>
        $"{value.Month}/{value.Day} ({DayNames[(int)value.DayOfWeek]})";

    /// <summary>2026년 12월 11일 (금)</summary>
    public static string DayWithYear(DateTime value) => $"{value.Year}년 {Day(value)}";

    /// <summary>12월 11일 (금) 08:30</summary>
    public static string DayTime(DateTime value) => $"{Day(value)} {value:HH:mm}";

    /// <summary>2026-12-11 08:30</summary>
    public static string Compact(DateTime value) => value.ToString("yyyy-MM-dd HH:mm");

    /// <summary>132/85</summary>
    public static string Bp(int systolic, int diastolic) => $"{systolic}/{diastolic}";
}
