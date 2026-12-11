using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Infrastructure.Repositories;
using tikibprecord.Tests.Infrastructure;

namespace tikibprecord.Tests.Core;

public class BpEntryUseCaseTests
{
    private static (BpEntryUseCase UseCase, BpRecordRepository Records, AppSettingRepository Settings) Create(TestDatabase db)
    {
        var records = new BpRecordRepository(db.Factory);
        var settings = new AppSettingRepository(db.Factory);
        return (new BpEntryUseCase(records, settings), records, settings);
    }

    [Fact]
    public async Task Save_StoresRecord_AndReturnsStage()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (useCase, records, _) = Create(db);

        var result = await useCase.SaveAsync(new BpEntryInput(
            new DateTime(2026, 12, 11, 7, 30, 0), 145, 92, 70, MeasureArm.Left, "아침", "  약 먹기 전  "));

        Assert.Equal(BpStage.Stage1, result.Stage);
        var saved = await records.GetByIdAsync(result.Id);
        Assert.NotNull(saved);
        Assert.Equal(145, saved.Systolic);
        Assert.Equal("약 먹기 전", saved.Memo);
    }

    [Fact]
    public async Task Save_BlankMemo_StoredAsNull()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (useCase, records, _) = Create(db);

        var result = await useCase.SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 7, 30, 0), 120, 80, null, null, " ", ""));

        var saved = await records.GetByIdAsync(result.Id);
        Assert.Null(saved!.Memo);
        Assert.Null(saved.TimeTag);
    }

    [Fact]
    public async Task Save_InvalidValues_Throws_AndStoresNothing()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (useCase, records, _) = Create(db);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            useCase.SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 7, 30, 0), 80, 90, null, null, null, null)));
        Assert.Equal(0, await records.CountAsync());
    }

    [Fact]
    public async Task UndoSave_RemovesRecord()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (useCase, records, _) = Create(db);
        var result = await useCase.SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 7, 30, 0), 120, 80, null, null, null, null));

        Assert.True(await useCase.UndoSaveAsync(result.Id));
        Assert.False(await useCase.UndoSaveAsync(result.Id));
        Assert.Equal(0, await records.CountAsync());
    }

    [Fact]
    public async Task LoadDefaults_ReturnsLatestRecordAndDefaultArm()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (useCase, _, settings) = Create(db);
        await useCase.SaveAsync(new BpEntryInput(new DateTime(2026, 12, 10, 7, 0, 0), 120, 80, null, null, null, null));
        await useCase.SaveAsync(new BpEntryInput(new DateTime(2026, 12, 11, 7, 0, 0), 131, 84, 66, null, null, null));
        await settings.SetAsync(SettingKeys.DefaultArm, "R");

        var defaults = await useCase.LoadDefaultsAsync();

        Assert.Equal(131, defaults.Latest!.Systolic);
        Assert.Equal(MeasureArm.Right, defaults.DefaultArm);
    }

    [Fact]
    public async Task LoadDefaults_EmptyDatabase()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (useCase, _, _) = Create(db);

        var defaults = await useCase.LoadDefaultsAsync();

        Assert.Null(defaults.Latest);
        Assert.Null(defaults.DefaultArm);
    }
}
