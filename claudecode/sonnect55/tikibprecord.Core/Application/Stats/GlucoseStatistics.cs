using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Application.Stats;

/// <summary>측정 시점별 혈당 요약</summary>
public sealed record GlucoseTimingSummary(GlucoseTiming Timing, int Count, double Average, int Min, int Max);

public static class GlucoseStatistics
{
    /// <summary>기록이 있는 측정 시점만, 열거형 순서(공복 → 임의)로</summary>
    public static IReadOnlyList<GlucoseTimingSummary> ByTiming(IEnumerable<GlucoseRecord> records) =>
        records
            .GroupBy(r => r.Timing)
            .OrderBy(g => g.Key)
            .Select(g => new GlucoseTimingSummary(
                g.Key, g.Count(), g.Average(r => r.Glucose), g.Min(r => r.Glucose), g.Max(r => r.Glucose)))
            .ToList();
}
