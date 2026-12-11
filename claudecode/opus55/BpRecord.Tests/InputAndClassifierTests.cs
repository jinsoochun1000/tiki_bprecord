using BpRecord.Core.Common;
using BpRecord.Core.Input;
using BpRecord.Core.Models;
using BpRecord.Core.Services;

namespace BpRecord.Tests;

public class NumPadTests
{
    private static void Type(BpInputModel m, string digits)
    {
        foreach (var ch in digits) m.PressDigit(ch - '0');
    }

    [Fact]
    public void Rule_example_132_85_72()
    {
        var m = new BpInputModel();
        Type(m, "132");
        Assert.Equal("132", m.Systolic);
        Assert.Equal(BpField.Diastolic, m.Active);
        Type(m, "85");
        Assert.Equal("85", m.Diastolic);
        Assert.Equal(BpField.Pulse, m.Active);
        Type(m, "72");
        Assert.Equal("72", m.Pulse);
        Assert.Equal(BpField.Pulse, m.Active); // 마지막 칸은 머문다
        Assert.True(m.CanSave);
    }

    [Theory]
    [InlineData("1", false)]
    [InlineData("2", false)]
    [InlineData("12", false)]
    [InlineData("29", false)]
    [InlineData("3", false)]
    [InlineData("30", true)]
    [InlineData("99", true)]
    [InlineData("100", true)]
    [InlineData("260", true)]
    public void IsComplete_rule(string digits, bool complete) =>
        Assert.Equal(complete, BpInputModel.IsComplete(digits));

    [Fact]
    public void Two_digit_systolic_advances()
    {
        var m = new BpInputModel();
        Type(m, "95");
        Assert.Equal(BpField.Diastolic, m.Active);
        Type(m, "60");
        Assert.Equal(BpField.Pulse, m.Active);
        Type(m, "110");
        Assert.Equal("110", m.Pulse);
    }

    [Fact]
    public void Leading_zero_ignored_and_max_three_digits()
    {
        var m = new BpInputModel();
        Type(m, "0");
        Assert.Equal("", m.Systolic);
        Type(m, "132");
        Type(m, "85");
        Type(m, "1009"); // 심박수 100 에서 완성, 9 는 무시
        Assert.Equal("100", m.Pulse);
    }

    [Fact]
    public void Backspace_on_empty_field_moves_back_and_deletes()
    {
        var m = new BpInputModel();
        Type(m, "132");
        Assert.Equal(BpField.Diastolic, m.Active);
        m.Backspace();
        Assert.Equal(BpField.Systolic, m.Active);
        Assert.Equal("13", m.Systolic);
        m.Backspace(); m.Backspace(); m.Backspace();
        Assert.Equal("", m.Systolic);
        Assert.Equal(BpField.Systolic, m.Active);
    }

    [Fact]
    public void Tapping_filled_field_then_typing_replaces()
    {
        var m = new BpInputModel();
        Type(m, "13285");
        m.Select(BpField.Systolic);
        Type(m, "128");
        Assert.Equal("128", m.Systolic);
        Assert.Equal("85", m.Diastolic);
        Assert.Equal(BpField.Diastolic, m.Active);
    }

    [Fact]
    public void Validation_messages_and_save_state()
    {
        var m = new BpInputModel();
        Type(m, "8090");
        Assert.False(m.CanSave);
        Assert.Equal("수축기가 이완기보다 커야 합니다.", m.ErrorFor(BpField.Diastolic));

        m.Clear();
        Type(m, "270");
        Assert.NotNull(m.ErrorFor(BpField.Systolic));
        Assert.False(m.CanSave);

        m.Clear();
        Type(m, "12080");
        Assert.True(m.CanSave); // 심박수 비어 있어도 저장 가능
        Assert.False(m.NeedsConfirmation);
    }

    [Fact]
    public void High_values_need_confirmation_once()
    {
        var m = new BpInputModel();
        Type(m, "18595");
        Assert.True(m.CanSave);
        Assert.True(m.NeedsConfirmation);
    }

    [Fact]
    public void Glucose_input_no_auto_advance()
    {
        var g = new GlucoseInputModel();
        g.PressDigit(2); g.PressDigit(5);
        Assert.True(g.CanSave); // 25
        g.PressDigit(0);
        Assert.Equal(250, g.GlucoseValue);
        g.PressDigit(1);
        Assert.Equal("250", g.Value);
        g.Clear(); g.PressDigit(7); g.PressDigit(0); g.PressDigit(0);
        Assert.False(g.CanSave);
        Assert.NotNull(g.Error);
    }
}

public class BpClassifierTests
{
    [Theory]
    [InlineData(119, 79, BpStage.Normal)]
    [InlineData(120, 79, BpStage.Elevated)]
    [InlineData(129, 79, BpStage.Elevated)]
    [InlineData(130, 79, BpStage.PreHypertension)]
    [InlineData(119, 80, BpStage.PreHypertension)]
    [InlineData(139, 89, BpStage.PreHypertension)]
    [InlineData(140, 70, BpStage.Stage1)]
    [InlineData(110, 90, BpStage.Stage1)]
    [InlineData(159, 99, BpStage.Stage1)]
    [InlineData(160, 70, BpStage.Stage2)]
    [InlineData(110, 100, BpStage.Stage2)]
    [InlineData(125, 95, BpStage.Stage1)]   // 높은 쪽 단계
    [InlineData(165, 85, BpStage.Stage2)]
    public void Boundaries(int s, int d, BpStage expected) =>
        Assert.Equal(expected, BpClassifier.Classify(s, d));

    [Fact]
    public void Every_stage_has_label() =>
        Assert.All(Enum.GetValues<BpStage>(), s => Assert.False(string.IsNullOrEmpty(BpClassifier.Label(s))));
}

public class StatsAndReminderTests
{
    private static BpReading R(string at, int s, int d, int? p = null, string? tag = null) =>
        new() { MeasuredAt = at, Systolic = s, Diastolic = d, Pulse = p, TimeTag = tag };

    [Fact]
    public void Summary_min_avg_max_and_morning_evening()
    {
        var list = new List<BpReading>
        {
            R("2026-12-10 07:00:00", 140, 90, 70),               // 아침(시간)
            R("2026-12-10 21:00:00", 120, 80),                   // 저녁(시간)
            R("2026-12-11 13:00:00", 130, 70, 80, TimeTags.Morning), // 태그 우선
        };
        var s = StatsService.Summarize(list);
        Assert.Equal(3, s.Count);
        Assert.Equal(new MinAvgMax(120, 130, 140), s.Systolic);
        Assert.Equal(new MinAvgMax(70, 75, 80), s.Pulse);
        Assert.Equal(2, s.Morning!.Count);
        Assert.Equal(135, s.Morning.Systolic);
        Assert.Equal(1, s.Evening!.Count);
        Assert.Equal(1, s.StageCounts[BpStage.Stage1]);
    }

    [Fact]
    public void Empty_summary_has_nulls()
    {
        var s = StatsService.Summarize(new List<BpReading>());
        Assert.Null(s.Systolic);
        Assert.Null(s.Morning);
    }

    [Theory]
    [InlineData("2026-12-01 10:00:00", 0, 14, false)]   // 10일 경과
    [InlineData("2026-11-27 10:00:00", 0, 14, true)]    // 14일 경과
    [InlineData("2026-12-10 10:00:00", 50, 14, true)]   // 신규 50건
    [InlineData("2026-12-10 10:00:00", 49, 14, false)]
    public void Reminder_policy(string last, int newCount, int days, bool show)
    {
        var now = new DateTime(2026, 12, 11, 10, 0, 0);
        Assert.Equal(show, BackupReminderPolicy.Evaluate(last, null, newCount, days, now).Show);
    }

    [Fact]
    public void Reminder_never_backed_up_uses_oldest_record()
    {
        var now = new DateTime(2026, 12, 11, 10, 0, 0);
        Assert.False(BackupReminderPolicy.Evaluate(null, null, 0, 14, now).Show);
        Assert.False(BackupReminderPolicy.Evaluate(null, "2026-12-05 10:00:00", 3, 14, now).Show);
        var r = BackupReminderPolicy.Evaluate(null, "2026-11-20 10:00:00", 3, 14, now);
        Assert.True(r.Show);
        Assert.True(r.NeverBackedUp);
    }

    [Fact]
    public void DbTime_round_trip()
    {
        var dt = new DateTime(2026, 1, 2, 3, 4, 5);
        Assert.Equal("2026-01-02 03:04:05", DbTime.ToDb(dt));
        Assert.Equal(dt, DbTime.FromDb("2026-01-02 03:04:05"));
    }
}
