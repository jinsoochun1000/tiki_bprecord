using tikibprecord.Core.Application.Input;
using tikibprecord.Core.Application.Stats;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Core.Domain.Services;
using tikibprecord.Infrastructure.Repositories;
using tikibprecord.Tests.Infrastructure;

namespace tikibprecord.Tests.Core;

public class GlucoseRulesTests
{
    [Theory]
    [InlineData(19, false)]
    [InlineData(20, true)]
    [InlineData(600, true)]
    [InlineData(601, false)]
    public void IsInRange_Boundaries(int value, bool expected) =>
        Assert.Equal(expected, GlucoseRules.IsInRange(value));

    [Theory]
    [InlineData(49, true)]
    [InlineData(50, false)]
    [InlineData(399, false)]
    [InlineData(400, true)]
    public void NeedsConfirmation_Boundaries(int value, bool expected) =>
        Assert.Equal(expected, GlucoseRules.NeedsConfirmation(value));

    [Theory]
    [InlineData(3, GlucoseTiming.Random)]
    [InlineData(4, GlucoseTiming.Fasting)]
    [InlineData(9, GlucoseTiming.Fasting)]
    [InlineData(10, GlucoseTiming.Random)]
    [InlineData(20, GlucoseTiming.Random)]
    [InlineData(21, GlucoseTiming.Bedtime)]
    [InlineData(2, GlucoseTiming.Bedtime)]
    public void SuggestTiming_ByHour(int hour, GlucoseTiming expected) =>
        Assert.Equal(expected, GlucoseRules.SuggestTiming(hour));

    [Fact]
    public void ToLabel_AllTimingsHaveLabels()
    {
        foreach (var t in Enum.GetValues<GlucoseTiming>())
        {
            Assert.False(string.IsNullOrWhiteSpace(t.ToLabel()));
        }
        Assert.Equal("식후 2시간", GlucoseTiming.AfterMeal2H.ToLabel());
    }
}

public class GlucoseEntryFormTests
{
    private static GlucoseEntryForm Type(params int[] digits)
    {
        var form = new GlucoseEntryForm();
        foreach (var d in digits)
        {
            form.PressDigit(d);
        }
        return form;
    }

    [Fact]
    public void ThreeDigits_CanSave()
    {
        var form = Type(1, 2, 5);
        Assert.Equal(125, form.Value);
        Assert.True(form.CanSave);
        Assert.Null(form.Error);
    }

    [Fact]
    public void LeadingZero_Ignored_AndMaxThreeDigits()
    {
        var form = Type(0, 1, 2, 3, 4);
        Assert.Equal("123", form.Digits);
    }

    [Fact]
    public void BelowMin_WhileTyping_NoError_ButCannotSave()
    {
        var form = Type(1);
        Assert.False(form.CanSave);
        Assert.Null(form.Error);
    }

    [Fact]
    public void AboveMax_ShowsError()
    {
        var form = Type(7, 0, 0);
        Assert.False(form.CanSave);
        Assert.NotNull(form.Error);
    }

    [Fact]
    public void Fill_ThenDigit_Replaces()
    {
        var form = new GlucoseEntryForm();
        form.Fill(140);
        form.PressDigit(9);
        Assert.Equal("9", form.Digits);
    }

    [Fact]
    public void Fill_ThenZero_KeepsValue()
    {
        var form = new GlucoseEntryForm();
        form.Fill(140);
        form.PressDigit(0);
        Assert.Equal("140", form.Digits);
    }

    [Fact]
    public void Backspace_CancelsReplace()
    {
        var form = new GlucoseEntryForm();
        form.Fill(140);
        form.Backspace();
        form.PressDigit(5);
        Assert.Equal("145", form.Digits);
    }

    [Fact]
    public void ConfirmationRange_Flagged()
    {
        Assert.True(Type(4, 5).NeedsConfirmation);
        Assert.True(Type(4, 5, 0).NeedsConfirmation);
        Assert.False(Type(1, 0, 0).NeedsConfirmation);
    }
}

public class GlucoseUseCaseTests
{
    private static readonly DateTime At = new(2026, 12, 11, 7, 30, 0);

    [Fact]
    public async Task Save_NormalizesMemo_AndLists()
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new GlucoseUseCase(new GlucoseRecordRepository(db.Factory));

        var saved = await useCase.SaveAsync(new GlucoseEntryInput(At, 110, GlucoseTiming.Fasting, "  공복  "));

        var list = await useCase.ListAsync(null, null);
        Assert.Single(list);
        Assert.Equal(110, list[0].Glucose);
        Assert.Equal("공복", list[0].Memo);
        Assert.Equal(saved.Id, (await useCase.GetLatestAsync())!.Id);
    }

    [Theory]
    [InlineData(19)]
    [InlineData(601)]
    public async Task Save_OutOfRange_Throws(int value)
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new GlucoseUseCase(new GlucoseRecordRepository(db.Factory));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            useCase.SaveAsync(new GlucoseEntryInput(At, value, GlucoseTiming.Random, null)));
        Assert.Empty(await useCase.ListAsync(null, null));
    }

    [Fact]
    public async Task Save_UndefinedTiming_Throws()
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new GlucoseUseCase(new GlucoseRecordRepository(db.Factory));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            useCase.SaveAsync(new GlucoseEntryInput(At, 100, (GlucoseTiming)99, null)));
    }

    [Fact]
    public async Task Update_Delete_Restore_RoundTrip()
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new GlucoseUseCase(new GlucoseRecordRepository(db.Factory));
        var saved = await useCase.SaveAsync(new GlucoseEntryInput(At, 110, GlucoseTiming.Fasting, null));

        Assert.True(await useCase.UpdateAsync(saved.Id, new GlucoseEntryInput(At.AddHours(2), 160, GlucoseTiming.AfterMeal2H, "점심")));
        var updated = await useCase.GetAsync(saved.Id);
        Assert.Equal(160, updated!.Glucose);
        Assert.Equal(GlucoseTiming.AfterMeal2H, updated.Timing);

        var deleted = await useCase.DeleteAsync(saved.Id);
        Assert.NotNull(deleted);
        Assert.Null(await useCase.GetAsync(saved.Id));

        await useCase.RestoreAsync(deleted);
        var restored = await useCase.GetAsync(saved.Id);
        Assert.Equal(160, restored!.Glucose);
        Assert.Equal("점심", restored.Memo);
    }

    [Fact]
    public async Task UndoSave_RemovesRecord()
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new GlucoseUseCase(new GlucoseRecordRepository(db.Factory));
        var saved = await useCase.SaveAsync(new GlucoseEntryInput(At, 110, GlucoseTiming.Fasting, null));

        Assert.True(await useCase.UndoSaveAsync(saved.Id));
        Assert.False(await useCase.UndoSaveAsync(saved.Id));
    }
}

public class GlucoseStatisticsTests
{
    private static GlucoseRecord R(int value, GlucoseTiming timing) =>
        new() { MeasuredAt = new DateTime(2026, 12, 11, 8, 0, 0), Glucose = value, Timing = timing };

    [Fact]
    public void ByTiming_GroupsInEnumOrder_OnlyPresent()
    {
        var result = GlucoseStatistics.ByTiming(
        [
            R(150, GlucoseTiming.AfterMeal2H),
            R(100, GlucoseTiming.Fasting),
            R(120, GlucoseTiming.Fasting),
        ]);

        Assert.Equal(2, result.Count);
        Assert.Equal(GlucoseTiming.Fasting, result[0].Timing);
        Assert.Equal(2, result[0].Count);
        Assert.Equal(110, result[0].Average);
        Assert.Equal(100, result[0].Min);
        Assert.Equal(120, result[0].Max);
        Assert.Equal(GlucoseTiming.AfterMeal2H, result[1].Timing);
    }

    [Fact]
    public void ByTiming_Empty() => Assert.Empty(GlucoseStatistics.ByTiming([]));
}
