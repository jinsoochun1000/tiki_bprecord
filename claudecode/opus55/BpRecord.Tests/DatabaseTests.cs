using BpRecord.Core.Common;
using BpRecord.Core.Data;
using BpRecord.Core.Models;
using SQLite;

namespace BpRecord.Tests;

public class DatabaseTests
{
    private static BpReading Bp(string at, int s, int d, int? p = null) =>
        new() { MeasuredAt = at, Systolic = s, Diastolic = d, Pulse = p };

    [Fact]
    public void Doc_ddl_and_embedded_script_are_identical()
    {
        var doc = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ddl", "001_init.sql"));
        var embedded = AppDatabase.LoadScripts().Single(s => s.Version == 1).Sql;
        Assert.Equal(doc.ReplaceLineEndings().TrimStart('﻿'), embedded.ReplaceLineEndings().TrimStart('﻿'));
    }

    [Fact]
    public async Task Migration_sets_user_version_and_is_idempotent()
    {
        await using var t = new TestDb();
        Assert.Equal(1, await t.Db.GetSchemaVersionAsync());
        Assert.Equal(AppDatabase.LatestSchemaVersion, await t.Db.GetSchemaVersionAsync());
        await t.Bp.InsertAsync(Bp("2026-12-11 07:00:00", 130, 85));
        await t.Db.DisposeAsync();

        // 다시 열어도 스크립트를 재실행하지 않고 데이터 유지
        var again = new AppDatabase(t.Db.DatabasePath);
        var conn = await again.GetConnectionAsync();
        Assert.Equal(1, await conn.ExecuteScalarAsync<int>("PRAGMA user_version"));
        Assert.Equal(1, await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM BP_RECORD"));
        await again.DisposeAsync();
    }

    [Fact]
    public async Task Crud_insert_get_update_delete_restore()
    {
        await using var t = new TestDb();
        var r = Bp("2026-12-11 07:00:00", 132, 85, 72);
        r.Arm = Arms.Left; r.TimeTag = TimeTags.Morning; r.Memo = "메모";
        var id = await t.Bp.InsertAsync(r);
        Assert.True(id > 0);

        var got = await t.Bp.GetAsync(id);
        Assert.NotNull(got);
        Assert.Equal((132, 85, 72, "L", "아침", "메모"), (got.Systolic, got.Diastolic, got.Pulse, got.Arm, got.TimeTag, got.Memo));
        Assert.True(DbTime.TryParse(got.CreatedAt, out _));

        got.Systolic = 128;
        await t.Bp.UpdateAsync(got);
        Assert.Equal(128, (await t.Bp.GetAsync(id))!.Systolic);

        var deleted = await t.Bp.DeleteAsync(id);
        Assert.NotNull(deleted);
        Assert.Null(await t.Bp.GetAsync(id));

        // 실행취소: 같은 ID, 같은 생성일시
        await t.Bp.RestoreAsync(deleted);
        var restored = await t.Bp.GetAsync(id);
        Assert.NotNull(restored);
        Assert.Equal(deleted.CreatedAt, restored.CreatedAt);
        Assert.Equal(128, restored.Systolic);
    }

    [Fact]
    public async Task Autoincrement_does_not_reuse_deleted_id()
    {
        await using var t = new TestDb();
        var id1 = await t.Bp.InsertAsync(Bp("2026-12-11 07:00:00", 132, 85));
        await t.Bp.DeleteAsync(id1);
        var id2 = await t.Bp.InsertAsync(Bp("2026-12-11 07:01:00", 132, 85));
        Assert.NotEqual(id1, id2);
    }

    [Fact]
    public async Task Range_query_is_half_open_and_newest_first()
    {
        await using var t = new TestDb();
        await t.Bp.InsertAsync(Bp("2026-12-01 07:00:00", 120, 80));
        await t.Bp.InsertAsync(Bp("2026-12-05 07:00:00", 121, 80));
        await t.Bp.InsertAsync(Bp("2026-12-10 07:00:00", 122, 80));

        var list = await t.Bp.GetRangeAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 10));
        Assert.Equal([121, 120], list.Select(x => x.Systolic));
        Assert.Equal(3, (await t.Bp.GetRangeAsync(null, null)).Count);
        Assert.Equal(122, (await t.Bp.GetLatestAsync())!.Systolic);
    }

    [Fact]
    public async Task Glucose_crud_and_settings_upsert()
    {
        await using var t = new TestDb();
        var id = await t.Glucose.InsertAsync(new GlucoseReading { MeasuredAt = "2026-12-11 07:00:00", Glucose = 98, Timing = GlucoseTimings.Fasting });
        Assert.Equal(98, (await t.Glucose.GetAsync(id))!.Glucose);
        var del = await t.Glucose.DeleteAsync(id);
        await t.Glucose.RestoreAsync(del!);
        Assert.Equal(1, await t.Glucose.CountAsync());

        await t.Settings.SetAsync(SettingKeys.BackupRemindDays, "14");
        await t.Settings.SetAsync(SettingKeys.BackupRemindDays, "7");
        Assert.Equal("7", await t.Settings.GetAsync(SettingKeys.BackupRemindDays));
        Assert.Null(await t.Settings.GetAsync("NOPE"));
    }

    /// <summary>C# 유효범위 상수와 DDL CHECK 가 같은지 (경계값 허용, 경계 밖 거부)</summary>
    [Theory]
    [InlineData(Limits.SystolicMin, Limits.DiastolicMin, Limits.PulseMin, true)]
    [InlineData(Limits.SystolicMax, Limits.DiastolicMax, Limits.PulseMax, true)]
    [InlineData(Limits.SystolicMin - 1, Limits.DiastolicMin, null, false)]
    [InlineData(Limits.SystolicMax + 1, 80, null, false)]
    [InlineData(120, Limits.DiastolicMin - 1, null, false)]
    [InlineData(Limits.SystolicMax, Limits.DiastolicMax + 1, null, false)]
    [InlineData(120, 80, Limits.PulseMin - 1, false)]
    [InlineData(120, 80, Limits.PulseMax + 1, false)]
    [InlineData(90, 90, null, false)]
    public async Task Limits_match_ddl_check(int s, int d, int? p, bool ok)
    {
        await using var t = new TestDb();
        var act = () => t.Bp.InsertAsync(Bp("2026-12-11 07:00:00", s, d, p));
        if (ok) await act();
        else await Assert.ThrowsAsync<SQLiteException>(act);
    }

    [Theory]
    [InlineData(Limits.GlucoseMin, true)]
    [InlineData(Limits.GlucoseMax, true)]
    [InlineData(Limits.GlucoseMin - 1, false)]
    [InlineData(Limits.GlucoseMax + 1, false)]
    public async Task Glucose_limits_match_ddl_check(int g, bool ok)
    {
        await using var t = new TestDb();
        var act = () => t.Glucose.InsertAsync(new GlucoseReading { MeasuredAt = "2026-12-11 07:00:00", Glucose = g, Timing = GlucoseTimings.Random });
        if (ok) await act();
        else await Assert.ThrowsAsync<SQLiteException>(act);
    }

    [Fact]
    public async Task Ddl_rejects_bad_datetime_format()
    {
        await using var t = new TestDb();
        await Assert.ThrowsAsync<SQLiteException>(() => t.Bp.InsertAsync(Bp("2026-12-11T07:00:00", 120, 80)));
    }
}
