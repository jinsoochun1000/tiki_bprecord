namespace tikibprecord.Core.Domain.Enums;

/// <summary>혈당 측정 시점. DB 저장값은 <see cref="Constants.CodeValues"/> 참조</summary>
public enum GlucoseTiming
{
    /// <summary>공복</summary>
    Fasting,

    /// <summary>식전</summary>
    BeforeMeal,

    /// <summary>식후 2시간</summary>
    AfterMeal2H,

    /// <summary>취침 전</summary>
    Bedtime,

    /// <summary>임의</summary>
    Random,
}
