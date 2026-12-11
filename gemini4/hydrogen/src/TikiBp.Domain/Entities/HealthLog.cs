using TikiBp.Domain.Enums;

namespace TikiBp.Domain.Entities;

/// <summary>
/// 개인 건강 기록 엔티티 (TB_HEALTH_LOG)
/// </summary>
public sealed class HealthLog
{
    /// <summary>LOG_ID (PK, GUID)</summary>
    public Guid LogId { get; set; } = Guid.NewGuid();

    /// <summary>MEASURE_DT (측정일시)</summary>
    public DateTime MeasureDt { get; set; } = DateTime.Now;

    /// <summary>SYSTOLIC (수축기 혈압, mmHg)</summary>
    public int? Systolic { get; set; }

    /// <summary>DIASTOLIC (이완기 혈압, mmHg)</summary>
    public int? Diastolic { get; set; }

    /// <summary>HEART_RATE (심박수, bpm)</summary>
    public int? HeartRate { get; set; }

    /// <summary>BLOOD_SUGAR (혈당, mg/dL, 선택 항목)</summary>
    public int? BloodSugar { get; set; }

    /// <summary>MEASURE_TIMING (측정 시점 태그)</summary>
    public MeasureTiming MeasureTiming { get; set; } = MeasureTiming.UponWaking;

    /// <summary>MEMO (특이사항 메모)</summary>
    public string? Memo { get; set; }

    /// <summary>CREATED_DT (등록일시)</summary>
    public DateTime CreatedDt { get; set; } = DateTime.Now;

    public bool HasAnyMeasurement =>
        Systolic.HasValue || Diastolic.HasValue || HeartRate.HasValue || BloodSugar.HasValue;
}
