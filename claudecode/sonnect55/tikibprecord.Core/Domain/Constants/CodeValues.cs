using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Domain.Constants;

/// <summary>열거형과 DB·백업 파일 코드값 사이 변환</summary>
public static class CodeValues
{
    public const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";

    public static string ToCode(this MeasureArm arm) => arm switch
    {
        MeasureArm.Left => "L",
        MeasureArm.Right => "R",
        _ => throw new ArgumentOutOfRangeException(nameof(arm)),
    };

    public static MeasureArm ToMeasureArm(string code) => code switch
    {
        "L" => MeasureArm.Left,
        "R" => MeasureArm.Right,
        _ => throw new ArgumentOutOfRangeException(nameof(code)),
    };

    public static string ToCode(this GlucoseTiming timing) => timing switch
    {
        GlucoseTiming.Fasting => "FASTING",
        GlucoseTiming.BeforeMeal => "BEFORE_MEAL",
        GlucoseTiming.AfterMeal2H => "AFTER_MEAL_2H",
        GlucoseTiming.Bedtime => "BEDTIME",
        GlucoseTiming.Random => "RANDOM",
        _ => throw new ArgumentOutOfRangeException(nameof(timing)),
    };

    public static GlucoseTiming ToGlucoseTiming(string code) => code switch
    {
        "FASTING" => GlucoseTiming.Fasting,
        "BEFORE_MEAL" => GlucoseTiming.BeforeMeal,
        "AFTER_MEAL_2H" => GlucoseTiming.AfterMeal2H,
        "BEDTIME" => GlucoseTiming.Bedtime,
        "RANDOM" => GlucoseTiming.Random,
        _ => throw new ArgumentOutOfRangeException(nameof(code)),
    };

    public static IReadOnlyList<string> GlucoseTimingCodes { get; } =
        Enum.GetValues<GlucoseTiming>().Select(t => t.ToCode()).ToArray();
}
