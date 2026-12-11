namespace tikibprecord.Core.Domain.Constants;

/// <summary>측정값 유효 범위 (DB CHECK 제약과 입력 검증이 함께 사용)</summary>
public static class MeasurementLimits
{
    public const int SystolicMin = 50;
    public const int SystolicMax = 260;

    public const int DiastolicMin = 30;
    public const int DiastolicMax = 160;

    public const int PulseMin = 30;
    public const int PulseMax = 220;

    public const int GlucoseMin = 20;
    public const int GlucoseMax = 600;

    /// <summary>범위 안이지만 저장 전에 한 번 더 확인받는 수축기 값 (이상)</summary>
    public const int SystolicConfirmAtOrAbove = 180;

    /// <summary>범위 안이지만 저장 전에 한 번 더 확인받는 이완기 값 (이상)</summary>
    public const int DiastolicConfirmAtOrAbove = 110;

    /// <summary>범위 안이지만 저장 전에 한 번 더 확인받는 혈당 값 (미만)</summary>
    public const int GlucoseConfirmBelow = 50;

    /// <summary>범위 안이지만 저장 전에 한 번 더 확인받는 혈당 값 (이상)</summary>
    public const int GlucoseConfirmAtOrAbove = 400;
}
