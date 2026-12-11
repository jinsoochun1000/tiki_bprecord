using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Domain.Services;

/// <summary>혈당 값 규칙과 측정 시점 이름</summary>
public static class GlucoseRules
{
    public static bool IsInRange(int glucose) =>
        glucose is >= MeasurementLimits.GlucoseMin and <= MeasurementLimits.GlucoseMax;

    /// <summary>잘못 누른 값일 수 있어 저장 전에 한 번 더 확인받는다.</summary>
    public static bool NeedsConfirmation(int glucose) =>
        glucose < MeasurementLimits.GlucoseConfirmBelow || glucose >= MeasurementLimits.GlucoseConfirmAtOrAbove;

    public static string ToLabel(this GlucoseTiming timing) => timing switch
    {
        GlucoseTiming.Fasting => "공복",
        GlucoseTiming.BeforeMeal => "식전",
        GlucoseTiming.AfterMeal2H => "식후 2시간",
        GlucoseTiming.Bedtime => "취침 전",
        GlucoseTiming.Random => "임의",
        _ => throw new ArgumentOutOfRangeException(nameof(timing)),
    };

    /// <summary>
    /// 처음 고를 측정 시점: 4~9시는 공복, 21~2시는 취침 전, 그 밖은 임의. 사용자가 바로 바꿀 수 있다.
    /// </summary>
    public static GlucoseTiming SuggestTiming(int hour) => hour switch
    {
        >= 4 and < 10 => GlucoseTiming.Fasting,
        >= 21 or < 3 => GlucoseTiming.Bedtime,
        _ => GlucoseTiming.Random,
    };
}
