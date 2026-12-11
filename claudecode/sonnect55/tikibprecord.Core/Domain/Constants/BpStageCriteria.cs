namespace tikibprecord.Core.Domain.Constants;

/// <summary>
/// 혈압 단계 기준값 (대한고혈압학회 진료지침 분류 기본값).
/// 기준을 바꿀 때는 이 클래스만 고친다.
/// </summary>
public static class BpStageCriteria
{
    /// <summary>수축기 이 값 이상이면 주의 (120)</summary>
    public const int SystolicElevated = 120;

    /// <summary>수축기 이 값 이상이면 고혈압 전단계 (130)</summary>
    public const int SystolicPreHypertension = 130;

    /// <summary>수축기 이 값 이상이면 고혈압 1기 (140)</summary>
    public const int SystolicStage1 = 140;

    /// <summary>수축기 이 값 이상이면 고혈압 2기 (160)</summary>
    public const int SystolicStage2 = 160;

    /// <summary>이완기 이 값 이상이면 고혈압 전단계 (80)</summary>
    public const int DiastolicPreHypertension = 80;

    /// <summary>이완기 이 값 이상이면 고혈압 1기 (90)</summary>
    public const int DiastolicStage1 = 90;

    /// <summary>이완기 이 값 이상이면 고혈압 2기 (100)</summary>
    public const int DiastolicStage2 = 100;
}
