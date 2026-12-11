namespace TikiBp.Domain.Enums;

/// <summary>
/// 측정 시점 태그 (TB_HEALTH_LOG.MEASURE_TIMING)
/// </summary>
public enum MeasureTiming
{
    /// <summary>기상 직후</summary>
    UponWaking = 0,

    /// <summary>공복</summary>
    Fasting = 1,

    /// <summary>식후 2시간</summary>
    PostMeal2h = 2,

    /// <summary>취침 전</summary>
    BeforeBed = 3,

    /// <summary>기타/평상시</summary>
    Other = 4
}

public static class MeasureTimingExtensions
{
    public static string ToKoreanLabel(this MeasureTiming timing) => timing switch
    {
        MeasureTiming.UponWaking => "기상후",
        MeasureTiming.Fasting => "공복",
        MeasureTiming.PostMeal2h => "식후2h",
        MeasureTiming.BeforeBed => "취침전",
        _ => "평상시"
    };
}
