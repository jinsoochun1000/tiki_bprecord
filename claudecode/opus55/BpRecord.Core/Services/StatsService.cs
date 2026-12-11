using BpRecord.Core.Models;

namespace BpRecord.Core.Services;

public sealed record MinAvgMax(int Min, double Avg, int Max);

public sealed record BpSummary(
    int Count,
    MinAvgMax? Systolic,
    MinAvgMax? Diastolic,
    MinAvgMax? Pulse,
    PeriodAverage? Morning,
    PeriodAverage? Evening,
    IReadOnlyDictionary<BpStage, int> StageCounts);

public sealed record PeriodAverage(int Count, double Systolic, double Diastolic);

public sealed record GlucoseSummary(int Count, MinAvgMax? All, IReadOnlyDictionary<string, MinAvgMax> ByTiming);

/// <summary>평균·최고·최저 계산 (Rules §3). MAUI 비의존.</summary>
public static class StatsService
{
    /// <summary>태그가 없을 때 아침으로 보는 시간대 [start, end)</summary>
    public const int MorningStartHour = 4;
    public const int MorningEndHour = 11;
    /// <summary>태그가 없을 때 저녁으로 보는 시간대 [start, end)</summary>
    public const int EveningStartHour = 18;
    public const int EveningEndHour = 24;

    public static BpSummary Summarize(IReadOnlyCollection<BpReading> list)
    {
        var stages = Enum.GetValues<BpStage>().ToDictionary(s => s, _ => 0);
        foreach (var r in list) stages[BpClassifier.Classify(r.Systolic, r.Diastolic)]++;

        var pulses = list.Where(r => r.Pulse.HasValue).Select(r => r.Pulse!.Value).ToList();

        return new BpSummary(
            list.Count,
            Calc(list.Select(r => r.Systolic).ToList()),
            Calc(list.Select(r => r.Diastolic).ToList()),
            Calc(pulses),
            Period(list.Where(IsMorning).ToList()),
            Period(list.Where(IsEvening).ToList()),
            stages);
    }

    public static GlucoseSummary Summarize(IReadOnlyCollection<GlucoseReading> list)
    {
        var byTiming = new Dictionary<string, MinAvgMax>();
        foreach (var g in list.GroupBy(x => x.Timing))
        {
            var c = Calc(g.Select(x => x.Glucose).ToList());
            if (c is not null) byTiming[g.Key] = c;
        }
        return new GlucoseSummary(list.Count, Calc(list.Select(x => x.Glucose).ToList()), byTiming);
    }

    /// <summary>아침: 태그 '아침' 이거나, 태그가 없고 04~10시 측정</summary>
    public static bool IsMorning(BpReading r) =>
        r.TimeTag == TimeTags.Morning
        || (string.IsNullOrEmpty(r.TimeTag) && r.MeasuredAtValue.Hour is >= MorningStartHour and < MorningEndHour);

    /// <summary>저녁: 태그 '저녁' 이거나, 태그가 없고 18~23시 측정</summary>
    public static bool IsEvening(BpReading r) =>
        r.TimeTag == TimeTags.Evening
        || (string.IsNullOrEmpty(r.TimeTag) && r.MeasuredAtValue.Hour is >= EveningStartHour and < EveningEndHour);

    private static MinAvgMax? Calc(IReadOnlyCollection<int> values) =>
        values.Count == 0 ? null : new MinAvgMax(values.Min(), values.Average(), values.Max());

    private static PeriodAverage? Period(IReadOnlyCollection<BpReading> list) =>
        list.Count == 0 ? null : new PeriodAverage(list.Count, list.Average(r => r.Systolic), list.Average(r => r.Diastolic));
}
