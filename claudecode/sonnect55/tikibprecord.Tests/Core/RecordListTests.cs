using tikibprecord.Core.Application.Records;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Infrastructure.Repositories;
using tikibprecord.Tests.Infrastructure;

namespace tikibprecord.Tests.Core;

public class PeriodRangeTests
{
    private static readonly DateTime Today = new(2026, 12, 11, 15, 30, 0);

    [Theory]
    [InlineData(RecordPeriod.Days7, 7)]
    [InlineData(RecordPeriod.Days30, 30)]
    [InlineData(RecordPeriod.Days90, 90)]
    public void RecentDays_IncludeToday(RecordPeriod period, int days)
    {
        var (from, to) = PeriodRange.Resolve(period, Today);

        Assert.Equal(Today.Date.AddDays(-(days - 1)), from);
        Assert.Equal(new DateTime(2026, 12, 11, 23, 59, 59), to);
    }

    [Fact]
    public void All_HasNoLimits()
    {
        Assert.Equal((null, null), PeriodRange.Resolve(RecordPeriod.All, Today));
    }

    [Fact]
    public void Custom_SwappedDates_AreCorrected_AndCoverWholeDays()
    {
        var (from, to) = PeriodRange.Resolve(RecordPeriod.Custom, Today, new DateTime(2026, 12, 10), new DateTime(2026, 12, 1));

        Assert.Equal(new DateTime(2026, 12, 1), from);
        Assert.Equal(new DateTime(2026, 12, 10, 23, 59, 59), to);
    }
}

public class RecordGroupingTests
{
    [Fact]
    public void ByDate_NewestDayFirst_KeepsOrderInsideDay()
    {
        var items = new[]
        {
            new DateTime(2026, 12, 11, 21, 0, 0),
            new DateTime(2026, 12, 11, 7, 0, 0),
            new DateTime(2026, 12, 9, 8, 0, 0),
            new DateTime(2026, 12, 10, 8, 0, 0),
        };

        var groups = RecordGrouping.ByDate(items, x => x);

        Assert.Equal([11, 10, 9], groups.Select(g => g.Date.Day));
        Assert.Equal([21, 7], groups[0].Items.Select(x => x.Hour));
    }
}

public class BpRecordUseCaseTests
{
    [Fact]
    public async Task List_ReturnsStagePerRecord()
    {
        await using var db = await TestDatabase.CreateAsync();
        var records = new BpRecordRepository(db.Factory);
        var entry = new BpEntryUseCase(records, new AppSettingRepository(db.Factory));
        await entry.SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 7, 0, 0), 118, 76, null, null, null, null));
        await entry.SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 8, 0, 0), 162, 95, null, null, null, null));

        var list = await new BpRecordUseCase(records).ListAsync(null, null);

        Assert.Equal([BpStage.Stage2, BpStage.Normal], list.Select(x => x.Stage));
    }

    [Fact]
    public async Task Update_ValidatesAndSaves()
    {
        await using var db = await TestDatabase.CreateAsync();
        var records = new BpRecordRepository(db.Factory);
        var useCase = new BpRecordUseCase(records);
        var saved = await new BpEntryUseCase(records, new AppSettingRepository(db.Factory))
            .SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 7, 0, 0), 130, 85, 70, MeasureArm.Left, "아침", "x"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            useCase.UpdateAsync(saved.Id, new BpEntryInput(new DateTime(2026, 12, 11, 7, 0, 0), 80, 85, null, null, null, null)));

        var ok = await useCase.UpdateAsync(saved.Id, new BpEntryInput(new DateTime(2026, 12, 10, 21, 5, 0), 126, 79, null, null, "저녁", " "));
        var loaded = await useCase.GetAsync(saved.Id);

        Assert.True(ok);
        Assert.Equal(new DateTime(2026, 12, 10, 21, 5, 0), loaded!.MeasuredAt);
        Assert.Equal((126, 79), (loaded.Systolic, loaded.Diastolic));
        Assert.Null(loaded.Pulse);
        Assert.Null(loaded.Arm);
        Assert.Equal("저녁", loaded.TimeTag);
        Assert.Null(loaded.Memo);
    }

    [Fact]
    public async Task Delete_ThenRestore()
    {
        await using var db = await TestDatabase.CreateAsync();
        var records = new BpRecordRepository(db.Factory);
        var useCase = new BpRecordUseCase(records);
        var saved = await new BpEntryUseCase(records, new AppSettingRepository(db.Factory))
            .SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 7, 0, 0), 130, 85, null, null, null, null));

        var deleted = await useCase.DeleteAsync(saved.Id);
        Assert.Empty(await useCase.ListAsync(null, null));

        await useCase.RestoreAsync(deleted!);
        Assert.Single(await useCase.ListAsync(null, null));
    }
}
