using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Domain.Entities;

/// <summary>혈당 측정 기록 (TB_GLUCOSE_RECORD)</summary>
public class GlucoseRecord : IAuditable
{
    public long Id { get; set; }

    /// <summary>측정일시 (로컬 시각, 초 단위)</summary>
    public DateTime MeasuredAt { get; set; }

    /// <summary>혈당 (mg/dL)</summary>
    public int Glucose { get; set; }

    public GlucoseTiming Timing { get; set; }

    public string? Memo { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
