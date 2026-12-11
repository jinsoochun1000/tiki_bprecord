namespace TikiBp.Domain.Enums;

/// <summary>
/// 혈압 및 혈당 상태 판별 등급 (정상/주의/위험)
/// </summary>
public enum HealthStatusLevel
{
    Unknown = 0,
    Normal = 1,
    Caution = 2,
    Danger = 3
}
