namespace tikibprecord.Core.Domain.Enums;

/// <summary>혈압 단계 (값이 클수록 높은 단계)</summary>
public enum BpStage
{
    /// <summary>정상</summary>
    Normal = 0,

    /// <summary>주의</summary>
    Elevated = 1,

    /// <summary>고혈압 전단계</summary>
    PreHypertension = 2,

    /// <summary>고혈압 1기</summary>
    Stage1 = 3,

    /// <summary>고혈압 2기</summary>
    Stage2 = 4,
}
