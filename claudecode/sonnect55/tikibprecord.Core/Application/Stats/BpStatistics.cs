using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Core.Domain.Services;

namespace tikibprecord.Core.Application.Stats;

/// <summary>아침 / 저녁 / 그 밖</summary>
public enum DayPart
{
    Morning,
    Evening,
    Other,
}

/// <summary>평균 (심박은 입력한 기록만으로 계산, 없으면 null)</summary>
public sealed record BpAverage(int Count, double Systolic, double Diastolic, double? Pulse);

/// <summary>단계별 건수와 비율 (0~1)</summary>
public sealed record StageShare(BpStage Stage, int Count, double Ratio);

/// <summary>하루 평균 (차트 한 점)</summary>
public sealed record DailyBp(DateTime Date, int Count, double Systolic, double Diastolic);

public sealed record BpSummary(
    BpAverage? Overall,
    BpRecord? Highest,
    BpRecord? Lowest,
    BpAverage? Morning,
    BpAverage? Evening,
    IReadOnlyList<StageShare> Stages,
    IReadOnlyList<DailyBp> Daily)
{
    public int Count => Overall?.Count ?? 0;
}

/// <summary>혈압 통계 (순수 계산, DB·UI 없음)</summary>
public static class BpStatistics
{
    public const string MorningTag = "아침";
    public const string EveningTag = "저녁";

    /// <summary>시간대 태그가 없을 때 아침으로 보는 시각: 04:00 ~ 11:59</summary>
    public const int MorningStartHour = 4;
    public const int MorningEndHour = 12;

    /// <summary>시간대 태그가 없을 때 저녁으로 보는 시각: 17:00 ~ 23:59</summary>
    public const int EveningStartHour = 17;

    /// <summary>"아침"/"저녁" 태그가 있으면 태그를 따르고, 없으면(다른 태그 포함) 측정 시각으로 나눈다.</summary>
    public static DayPart ClassifyDayPart(BpRecord record)
    {
        switch (record.TimeTag)
        {
            case MorningTag:
                return DayPart.Morning;
            case EveningTag:
                return DayPart.Evening;
        }

        var hour = record.MeasuredAt.Hour;
        if (hour is >= MorningStartHour and < MorningEndHour)
        {
            return DayPart.Morning;
        }
        return hour >= EveningStartHour ? DayPart.Evening : DayPart.Other;
    }

    public static BpSummary Summarize(IEnumerable<BpRecord> records)
    {
        var list = records.ToList();
        if (list.Count == 0)
        {
            return new BpSummary(null, null, null, null, null, [], []);
        }

        var stages = Enum.GetValues<BpStage>()
            .Select(stage => (stage, count: list.Count(r => BpClassifier.Classify(r.Systolic, r.Diastolic) == stage)))
            .Select(x => new StageShare(x.stage, x.count, (double)x.count / list.Count))
            .ToList();

        var daily = list
            .GroupBy(r => r.MeasuredAt.Date)
            .OrderBy(g => g.Key)
            .Select(g => new DailyBp(g.Key, g.Count(), g.Average(r => r.Systolic), g.Average(r => r.Diastolic)))
            .ToList();

        // 최고·최저는 수축기 기준, 같으면 이완기, 그다음 최근 기록
        var highest = list
            .OrderByDescending(r => r.Systolic).ThenByDescending(r => r.Diastolic).ThenByDescending(r => r.MeasuredAt)
            .First();
        var lowest = list
            .OrderBy(r => r.Systolic).ThenBy(r => r.Diastolic).ThenByDescending(r => r.MeasuredAt)
            .First();

        return new BpSummary(
            Average(list),
            highest,
            lowest,
            Average(list.Where(r => ClassifyDayPart(r) == DayPart.Morning).ToList()),
            Average(list.Where(r => ClassifyDayPart(r) == DayPart.Evening).ToList()),
            stages,
            daily);
    }

    public static BpAverage? Average(IReadOnlyCollection<BpRecord> records)
    {
        if (records.Count == 0)
        {
            return null;
        }

        var pulses = records.Where(r => r.Pulse.HasValue).Select(r => r.Pulse!.Value).ToList();
        return new BpAverage(
            records.Count,
            records.Average(r => r.Systolic),
            records.Average(r => r.Diastolic),
            pulses.Count == 0 ? null : pulses.Average());
    }
}
