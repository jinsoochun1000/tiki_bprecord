using static tikibprecord.Core.Domain.Constants.MeasurementLimits;

namespace tikibprecord.Core.Domain.Services;

/// <summary>혈압 측정값 유효성 규칙 (DB CHECK 제약과 같은 기준)</summary>
public static class BpValueRules
{
    public static bool IsSystolicInRange(int value) => value is >= SystolicMin and <= SystolicMax;

    public static bool IsDiastolicInRange(int value) => value is >= DiastolicMin and <= DiastolicMax;

    public static bool IsPulseInRange(int value) => value is >= PulseMin and <= PulseMax;

    public static bool IsValid(int systolic, int diastolic, int? pulse) =>
        IsSystolicInRange(systolic)
        && IsDiastolicInRange(diastolic)
        && systolic > diastolic
        && (pulse is null || IsPulseInRange(pulse.Value));

    /// <summary>범위 안이지만 비정상적으로 높아 저장 전 확인이 필요한 값인지</summary>
    public static bool NeedsConfirmation(int systolic, int diastolic) =>
        systolic >= SystolicConfirmAtOrAbove || diastolic >= DiastolicConfirmAtOrAbove;
}
