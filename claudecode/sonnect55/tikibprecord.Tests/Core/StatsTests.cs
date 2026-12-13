using tikibprecord.Core.Application.Stats;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Tests.Core;

public class BpStatisticsTests
{
    private static BpRecord R(string at, int sys, int dia, int? pulse = null, string? tag = null) => new()
    {
        MeasuredAt = DateTime.Parse(at),
        Systolic = sys,
        Diastolic = dia,
        Pulse = pulse,
        TimeTag = tag,
    };

    [Fact]
    public void Empty_HasNoAverages_AndNoSeries()
    {
        var s = BpStatistics.Summarize([]);

        Assert.Equal(0, s.Count);
        Assert.Null(s.Overall);
        Assert.Null(s.Highest);
        Assert.Null(s.Morning);
        Assert.Empty(s.Stages);
        Assert.Empty(s.Daily);
    }

    [Fact]
    public void Overall_Average_PulseOnlyFromRecordsWithPulse()
    {
        var s = BpStatistics.Summarize(
        [
            R("2026-12-10 08:00", 130, 80, 70),
            R("2026-12-10 20:00", 120, 76),
            R("2026-12-11 08:00", 140, 90, 80),
        ]);

        Assert.Equal(3, s.Count);
        Assert.Equal(130, s.Overall!.Systolic);
        Assert.Equal(82, s.Overall.Diastolic);
        Assert.Equal(75, s.Overall.Pulse);
    }

    [Fact]
    public void Highest_AndLowest_BySystolic_ThenDiastolic()
    {
        var s = BpStatistics.Summarize(
        [
            R("2026-12-10 08:00", 150, 85),
            R("2026-12-10 09:00", 150, 95),
            R("2026-12-11 08:00", 110, 70),
            R("2026-12-11 09:00", 110, 65),
        ]);

        Assert.Equal((150, 95), (s.Highest!.Systolic, s.Highest.Diastolic));
        Assert.Equal((110, 65), (s.Lowest!.Systolic, s.Lowest.Diastolic));
    }

    [Theory]
    [InlineData("2026-12-11 03:59", null, DayPart.Other)]
    [InlineData("2026-12-11 04:00", null, DayPart.Morning)]
    [InlineData("2026-12-11 11:59", null, DayPart.Morning)]
    [InlineData("2026-12-11 12:00", null, DayPart.Other)]
    [InlineData("2026-12-11 16:59", null, DayPart.Other)]
    [InlineData("2026-12-11 17:00", null, DayPart.Evening)]
    [InlineData("2026-12-11 23:59", null, DayPart.Evening)]
    [InlineData("2026-12-11 14:00", "아침", DayPart.Morning)]
    [InlineData("2026-12-11 07:00", "저녁", DayPart.Evening)]
    [InlineData("2026-12-11 07:00", "복약 후", DayPart.Morning)]
    public void DayPart_TagFirst_ThenHour(string at, string? tag, DayPart expected)
    {
        Assert.Equal(expected, BpStatistics.ClassifyDayPart(R(at, 120, 80, tag: tag)));
    }

    [Fact]
    public void MorningEvening_Averages()
    {
        var s = BpStatistics.Summarize(
        [
            R("2026-12-10 07:00", 140, 90),
            R("2026-12-11 07:00", 130, 84),
            R("2026-12-11 21:00", 120, 76),
            R("2026-12-11 14:00", 200, 100), // 오후 → 어느 쪽에도 넣지 않는다
        ]);

        Assert.Equal(2, s.Morning!.Count);
        Assert.Equal(135, s.Morning.Systolic);
        Assert.Equal(87, s.Morning.Diastolic);
        Assert.Equal(1, s.Evening!.Count);
        Assert.Equal(120, s.Evening.Systolic);
    }

    [Fact]
    public void Stages_AllFiveListed_InOrder_RatiosSumToOne()
    {
        var s = BpStatistics.Summarize(
        [
            R("2026-12-11 07:00", 118, 76), // 정상
            R("2026-12-11 08:00", 124, 80), // 전단계 (이완기 80)
            R("2026-12-11 09:00", 132, 85), // 전단계
            R("2026-12-11 10:00", 165, 101), // 2기
        ]);

        Assert.Equal(Enum.GetValues<BpStage>(), s.Stages.Select(x => x.Stage));
        Assert.Equal([1, 0, 2, 0, 1], s.Stages.Select(x => x.Count));
        Assert.Equal(1.0, s.Stages.Sum(x => x.Ratio), 6);
    }

    [Fact]
    public void Daily_GroupsByDate_Ascending_WithAverages()
    {
        var s = BpStatistics.Summarize(
        [
            R("2026-12-11 20:00", 130, 80),
            R("2026-12-09 08:00", 120, 70),
            R("2026-12-11 08:00", 140, 90),
        ]);

        Assert.Equal([new DateTime(2026, 12, 9), new DateTime(2026, 12, 11)], s.Daily.Select(d => d.Date));
        Assert.Equal(new DailyBp(new DateTime(2026, 12, 11), 2, 135, 85), s.Daily[1]);
    }
}

public class ChartScaleTests
{
    [Fact]
    public void YDomain_NoValues_ShowsGuides()
    {
        Assert.Equal((80, 160), ChartScale.YDomain([]));
    }

    [Fact]
    public void YDomain_IncludesGuides_AndValues_On20Steps()
    {
        Assert.Equal((60, 160), ChartScale.YDomain([118, 76]));
        Assert.Equal((40, 200), ChartScale.YDomain([185, 55]));
    }

    [Fact]
    public void YDomain_NeverBelowZero()
    {
        Assert.Equal(0, ChartScale.YDomain([5]).Min);
    }

    [Fact]
    public void YTicks_Every20()
    {
        Assert.Equal([60, 80, 100, 120, 140, 160], ChartScale.YTicks(60, 160));
    }

    [Theory]
    [InlineData(0, new int[0])]
    [InlineData(1, new[] { 0 })]
    [InlineData(3, new[] { 0, 1, 2 })]
    [InlineData(30, new[] { 0, 10, 19, 29 })]
    public void XLabels_FirstAndLastAlways(int count, int[] expected)
    {
        Assert.Equal(expected, ChartScale.XLabelIndexes(count));
    }
}
