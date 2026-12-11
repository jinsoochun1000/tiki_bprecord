using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Infrastructure.Repositories;

namespace tikibprecord.Tests.Infrastructure;

public class BpRecordRepositoryTests
{
    private static BpRecord NewRecord(DateTime measuredAt, int sys = 132, int dia = 85, int? pulse = 72) => new()
    {
        MeasuredAt = measuredAt,
        Systolic = sys,
        Diastolic = dia,
        Pulse = pulse,
        Arm = MeasureArm.Left,
        TimeTag = "아침",
        Memo = "메모",
    };

    [Fact]
    public async Task Add_ThenGetById_ReturnsSameValues()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);

        var added = await repo.AddAsync(NewRecord(new DateTime(2026, 12, 11, 7, 5, 0)));
        var loaded = await repo.GetByIdAsync(added.Id);

        Assert.True(added.Id > 0);
        Assert.NotNull(loaded);
        Assert.Equal(new DateTime(2026, 12, 11, 7, 5, 0), loaded.MeasuredAt);
        Assert.Equal(132, loaded.Systolic);
        Assert.Equal(85, loaded.Diastolic);
        Assert.Equal(72, loaded.Pulse);
        Assert.Equal(MeasureArm.Left, loaded.Arm);
        Assert.Equal("아침", loaded.TimeTag);
        Assert.Equal("메모", loaded.Memo);
    }

    [Fact]
    public async Task Add_StoresLocalTextFormat_AndTruncatesFractionalSeconds()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);

        var added = await repo.AddAsync(NewRecord(new DateTime(2026, 12, 11, 7, 5, 9).AddMilliseconds(789)));

        Assert.Equal("2026-12-11 07:05:09", await db.ScalarAsync($"SELECT MEASURED_AT FROM TB_BP_RECORD WHERE ID = {added.Id}"));
        Assert.Equal("L", await db.ScalarAsync($"SELECT ARM FROM TB_BP_RECORD WHERE ID = {added.Id}"));
        Assert.Equal("2026-12-11 08:30:15", await db.ScalarAsync($"SELECT CREATED_AT FROM TB_BP_RECORD WHERE ID = {added.Id}"));
    }

    [Fact]
    public async Task Add_OptionalFieldsEmpty_IsAllowed()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);

        var added = await repo.AddAsync(new BpRecord { MeasuredAt = new DateTime(2026, 12, 11, 7, 0, 0), Systolic = 120, Diastolic = 80 });
        var loaded = await repo.GetByIdAsync(added.Id);

        Assert.NotNull(loaded);
        Assert.Null(loaded.Pulse);
        Assert.Null(loaded.Arm);
        Assert.Null(loaded.TimeTag);
        Assert.Null(loaded.Memo);
    }

    [Theory]
    [InlineData(80, 80, 70)]    // 수축기 = 이완기
    [InlineData(70, 80, 70)]    // 수축기 < 이완기
    [InlineData(49, 30, 70)]    // 수축기 하한 미만
    [InlineData(261, 90, 70)]   // 수축기 상한 초과
    [InlineData(120, 29, 70)]   // 이완기 하한 미만
    [InlineData(200, 161, 70)]  // 이완기 상한 초과
    [InlineData(120, 80, 29)]   // 심박수 하한 미만
    [InlineData(120, 80, 221)]  // 심박수 상한 초과
    public async Task Add_InvalidValues_IsRejectedByDatabase(int sys, int dia, int pulse)
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);

        await Assert.ThrowsAsync<DbUpdateException>(() => repo.AddAsync(NewRecord(new DateTime(2026, 12, 11, 7, 0, 0), sys, dia, pulse)));
        Assert.Equal(0, await repo.CountAsync());
    }

    [Theory]
    [InlineData(50, 30, 30)]
    [InlineData(260, 160, 220)]
    public async Task Add_BoundaryValues_IsAccepted(int sys, int dia, int pulse)
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);

        await repo.AddAsync(NewRecord(new DateTime(2026, 12, 11, 7, 0, 0), sys, dia, pulse));

        Assert.Equal(1, await repo.CountAsync());
    }

    [Fact]
    public async Task Update_ChangesValuesAndUpdatedAt_KeepsCreatedAt()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);
        var added = await repo.AddAsync(NewRecord(new DateTime(2026, 12, 11, 7, 0, 0)));
        var createdAt = added.CreatedAt;

        db.Clock.Advance(TimeSpan.FromMinutes(10));
        var updated = await repo.UpdateAsync(new BpRecord
        {
            Id = added.Id,
            MeasuredAt = new DateTime(2026, 12, 11, 7, 30, 0),
            Systolic = 145,
            Diastolic = 92,
            Arm = MeasureArm.Right,
        });
        var loaded = await repo.GetByIdAsync(added.Id);

        Assert.True(updated);
        Assert.NotNull(loaded);
        Assert.Equal(145, loaded.Systolic);
        Assert.Equal(92, loaded.Diastolic);
        Assert.Null(loaded.Pulse);
        Assert.Equal(MeasureArm.Right, loaded.Arm);
        Assert.Equal(createdAt, loaded.CreatedAt);
        Assert.Equal(createdAt.AddMinutes(10), loaded.UpdatedAt);
    }

    [Fact]
    public async Task Update_MissingId_ReturnsFalse()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);

        var record = NewRecord(new DateTime(2026, 12, 11, 7, 0, 0));
        record.Id = 999;

        Assert.False(await repo.UpdateAsync(record));
    }

    [Fact]
    public async Task Delete_ThenRestore_BringsBackSameRecord()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);
        var added = await repo.AddAsync(NewRecord(new DateTime(2026, 12, 11, 7, 0, 0)));

        db.Clock.Advance(TimeSpan.FromSeconds(3));
        var deleted = await repo.DeleteAsync(added.Id);
        Assert.NotNull(deleted);
        Assert.Null(await repo.GetByIdAsync(added.Id));

        await repo.RestoreAsync(deleted);
        var restored = await repo.GetByIdAsync(added.Id);

        Assert.NotNull(restored);
        Assert.Equal(added.Systolic, restored.Systolic);
        Assert.Equal(added.MeasuredAt, restored.MeasuredAt);
        Assert.Equal(added.CreatedAt, restored.CreatedAt);
    }

    [Fact]
    public async Task Delete_MissingId_ReturnsNull()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);

        Assert.Null(await repo.DeleteAsync(999));
    }

    [Fact]
    public async Task GetList_FiltersByPeriod_InclusiveAndNewestFirst()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);
        foreach (var day in new[] { 1, 5, 10, 11, 20 })
        {
            await repo.AddAsync(NewRecord(new DateTime(2026, 12, day, 8, 0, 0)));
        }

        var list = await repo.GetListAsync(new DateTime(2026, 12, 5, 8, 0, 0), new DateTime(2026, 12, 11, 8, 0, 0));
        var all = await repo.GetListAsync();

        Assert.Equal([11, 10, 5], list.Select(x => x.MeasuredAt.Day));
        Assert.Equal(5, all.Count);
        Assert.Equal(20, (await repo.GetLatestAsync())!.MeasuredAt.Day);
    }

    [Fact]
    public async Task GetLatest_EmptyTable_ReturnsNull()
    {
        await using var db = await TestDatabase.CreateAsync();

        Assert.Null(await new BpRecordRepository(db.Factory).GetLatestAsync());
    }

    [Fact]
    public async Task CountCreatedSince_CountsOnlyNewerRows()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new BpRecordRepository(db.Factory);
        await repo.AddAsync(NewRecord(new DateTime(2026, 12, 1, 8, 0, 0)));
        var backupAt = db.Clock.GetLocalNow().DateTime;

        db.Clock.Advance(TimeSpan.FromMinutes(1));
        await repo.AddAsync(NewRecord(new DateTime(2026, 12, 2, 8, 0, 0)));
        await repo.AddAsync(NewRecord(new DateTime(2026, 12, 3, 8, 0, 0)));

        Assert.Equal(2, await repo.CountCreatedSinceAsync(backupAt));
        Assert.Equal(3, await repo.CountAsync());
    }
}
