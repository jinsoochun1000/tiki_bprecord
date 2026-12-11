using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Domain.Entities;

/// <summary>혈압 측정 기록 (TB_BP_RECORD)</summary>
public class BpRecord : IAuditable
{
    public long Id { get; set; }

    /// <summary>측정일시 (로컬 시각, 초 단위)</summary>
    public DateTime MeasuredAt { get; set; }

    /// <summary>수축기 혈압 (mmHg)</summary>
    public int Systolic { get; set; }

    /// <summary>이완기 혈압 (mmHg)</summary>
    public int Diastolic { get; set; }

    /// <summary>심박수 (bpm), 선택</summary>
    public int? Pulse { get; set; }

    /// <summary>측정 팔, 선택</summary>
    public MeasureArm? Arm { get; set; }

    /// <summary>아침 / 저녁 / 복약 전 / 복약 후 등, 선택</summary>
    public string? TimeTag { get; set; }

    public string? Memo { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
