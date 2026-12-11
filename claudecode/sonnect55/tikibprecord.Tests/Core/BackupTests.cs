using System.Text;
using tikibprecord.Core.Application.Backup;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Infrastructure.Repositories;
using tikibprecord.Tests.Infrastructure;

namespace tikibprecord.Tests.Core;

public class BackupTests
{
    private sealed class MemoryStore : IInternalBackupStore
    {
        public List<(string Name, byte[] Content)> Saved { get; } = [];

        public Task SaveAsync(string fileName, byte[] content, CancellationToken ct = default)
        {
            Saved.Add((fileName, content));
            return Task.CompletedTask;
        }
    }

    private sealed record Ctx(
        TestDatabase Db, BackupUseCase UseCase, BpRecordRepository Bp, GlucoseRecordRepository Glucose,
        AppSettingRepository Settings, MemoryStore Store);

    private static Ctx Create(TestDatabase db)
    {
        var bp = new BpRecordRepository(db.Factory);
        var glucose = new GlucoseRecordRepository(db.Factory);
        var settings = new AppSettingRepository(db.Factory);
        var store = new MemoryStore();
        return new Ctx(db, new BackupUseCase(new BackupRepository(db.Factory), bp, glucose, settings, store, db.Clock),
            bp, glucose, settings, store);
    }

    private static async Task SeedAsync(Ctx c)
    {
        await c.Bp.AddAsync(new BpRecord { MeasuredAt = new DateTime(2025, 1, 3, 7, 10, 0), Systolic = 132, Diastolic = 85, Pulse = 72, Arm = MeasureArm.Left, TimeTag = "아침", Memo = "약 먹기 전, \"두 번째\" 측정" });
        await c.Bp.AddAsync(new BpRecord { MeasuredAt = new DateTime(2026, 12, 10, 21, 0, 0), Systolic = 118, Diastolic = 76 });
        await c.Bp.AddAsync(new BpRecord { MeasuredAt = new DateTime(2026, 6, 1, 8, 0, 0), Systolic = 165, Diastolic = 101, Pulse = 90, Arm = MeasureArm.Right, Memo = "=SUM(A1)" });
        await c.Glucose.AddAsync(new GlucoseRecord { MeasuredAt = new DateTime(2026, 12, 10, 7, 0, 0), Glucose = 105, Timing = GlucoseTiming.Fasting });
        await c.Settings.SetAsync(SettingKeys.FontScale, "LARGE");
    }

    private static string Snapshot(IEnumerable<BpRecord> bp) => string.Join("\n", bp
        .OrderBy(r => r.MeasuredAt)
        .Select(r => $"{r.MeasuredAt:s}|{r.Systolic}|{r.Diastolic}|{r.Pulse}|{r.Arm}|{r.TimeTag}|{r.Memo}|{r.CreatedAt:s}|{r.UpdatedAt:s}"));

    [Fact]
    public async Task ExportThenImport_IntoEmptyDatabase_RestoresIdenticalData()
    {
        await using var source = await TestDatabase.CreateAsync();
        var s = Create(source);
        await SeedAsync(s);
        var file = await s.UseCase.CreateBackupAsync(null);

        await using var target = await TestDatabase.CreateAsync();
        var t = Create(target);
        target.Clock.Advance(TimeSpan.FromDays(30));
        var result = await t.UseCase.ImportAsync(t.UseCase.Read(file.Content, null), ImportMode.Merge);

        Assert.Equal(new ImportResult(4, 0), result);
        Assert.Equal(Snapshot(await s.Bp.GetListAsync()), Snapshot(await t.Bp.GetListAsync()));
        var g = Assert.Single(await t.Glucose.GetListAsync());
        Assert.Equal((105, GlucoseTiming.Fasting), (g.Glucose, g.Timing));
    }

    [Fact]
    public async Task Export_FileNameAndStructure()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);
        await SeedAsync(c);

        var file = await c.UseCase.CreateBackupAsync(null);
        var json = Encoding.UTF8.GetString(file.Content);

        Assert.Equal("tikibprecord_backup_20261211_0830.json", file.FileName);
        Assert.Contains("\"app\": \"tikibprecord\"", json);
        Assert.Contains("\"schemaVersion\": 1", json);
        Assert.Contains("\"tikibprecords\"", json);
        Assert.Contains("\"bp\": 3", json);
        Assert.DoesNotContain(SettingKeys.LastBackupAt, json);
    }

    [Fact]
    public async Task Merge_SkipsDuplicates_IncludingDuplicatesInsideFile()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);
        await SeedAsync(c);
        var file = await c.UseCase.CreateBackupAsync(null);
        var loaded = c.UseCase.Read(file.Content, null);
        loaded.Document.BpRecords!.Add(new BpRecordDto { MeasuredAt = "2026-12-11 06:00:00", Systolic = 121, Diastolic = 79 });
        loaded.Document.BpRecords!.Add(new BpRecordDto { MeasuredAt = "2026-12-11 06:00:00", Systolic = 121, Diastolic = 79 });

        var result = await c.UseCase.ImportAsync(loaded, ImportMode.Merge);

        Assert.Equal(new ImportResult(1, 5), result);
        Assert.Equal(4, await c.Bp.CountAsync());
    }

    [Fact]
    public async Task Merge_SameTimeDifferentValues_IsNotDuplicate()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);
        await SeedAsync(c);
        var loaded = c.UseCase.Read((await c.UseCase.CreateBackupAsync(null)).Content, null);
        loaded.Document.BpRecords![0].Systolic = 140;

        var result = await c.UseCase.ImportAsync(loaded, ImportMode.Merge);

        Assert.Equal(1, result.Added);
    }

    [Fact]
    public async Task Replace_DeletesExisting_RestoresSettings_AndKeepsInternalBackup()
    {
        await using var source = await TestDatabase.CreateAsync();
        var s = Create(source);
        await s.Bp.AddAsync(new BpRecord { MeasuredAt = new DateTime(2026, 1, 1, 8, 0, 0), Systolic = 120, Diastolic = 80 });
        await s.Settings.SetAsync(SettingKeys.BackupRemindDays, "7");
        var file = await s.UseCase.CreateBackupAsync(null);

        await using var target = await TestDatabase.CreateAsync();
        var t = Create(target);
        await SeedAsync(t);
        var result = await t.UseCase.ImportAsync(t.UseCase.Read(file.Content, null), ImportMode.Replace);

        Assert.Equal(new ImportResult(1, 0), result);
        Assert.Equal(1, await t.Bp.CountAsync());
        Assert.Equal(0, await t.Glucose.CountAsync());
        Assert.Equal("7", await t.Settings.GetAsync(SettingKeys.BackupRemindDays));
        var (name, content) = Assert.Single(t.Store.Saved);
        Assert.StartsWith("before_replace_", name);
        Assert.Equal(3, t.UseCase.Read(content, null).Preview.BpCount);
    }

    [Fact]
    public async Task Import_InvalidRow_RollsBackEverything_AndReportsRowNumber()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);
        await SeedAsync(c);
        var json = Encoding.UTF8.GetString((await c.UseCase.CreateBackupAsync(null)).Content)
            .Replace("\"systolic\": 118", "\"systolic\": 70");

        var ex = Assert.Throws<BackupException>(() => c.UseCase.Read(Encoding.UTF8.GetBytes(json), null));

        Assert.Equal(BackupErrorKind.InvalidRows, ex.Kind);
        Assert.Contains("혈압 3번째 기록", ex.Message);
    }

    [Theory]
    [InlineData("{\"app\":\"other\",\"schemaVersion\":1}", BackupErrorKind.WrongApp)]
    [InlineData("{\"app\":\"tikibprecord\",\"schemaVersion\":2}", BackupErrorKind.NewerVersion)]
    [InlineData("{\"app\":\"tikibprecord\",\"schemaVersion\":0}", BackupErrorKind.InvalidFormat)]
    [InlineData("not json", BackupErrorKind.InvalidFormat)]
    public void Read_RejectsWrongFiles(string content, BackupErrorKind expected)
    {
        var ex = Assert.Throws<BackupException>(() => BackupConverter.Parse(Encoding.UTF8.GetBytes(content), null));

        Assert.Equal(expected, ex.Kind);
    }

    [Fact]
    public void NewerVersion_TellsUserToUpdate()
    {
        var ex = Assert.Throws<BackupException>(() =>
            BackupConverter.Parse(Encoding.UTF8.GetBytes("{\"app\":\"tikibprecord\",\"schemaVersion\":9}"), null));

        Assert.Contains("앱을 업데이트하세요", ex.Message);
    }

    [Fact]
    public async Task EncryptedBackup_RoundTrip_AndWrongPassword()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);
        await SeedAsync(c);

        var file = await c.UseCase.CreateBackupAsync("비밀번호123");

        Assert.EndsWith(".bpbak", file.FileName);
        Assert.True(BackupCrypto.IsEncrypted(file.Content));
        Assert.DoesNotContain("tikibprecord", Encoding.UTF8.GetString(file.Content));
        Assert.Equal(BackupErrorKind.PasswordRequired, Assert.Throws<BackupException>(() => c.UseCase.Read(file.Content, null)).Kind);
        Assert.Equal(BackupErrorKind.WrongPassword, Assert.Throws<BackupException>(() => c.UseCase.Read(file.Content, "틀림")).Kind);
        Assert.Equal(3, c.UseCase.Read(file.Content, "비밀번호123").Preview.BpCount);
    }

    [Fact]
    public void EncryptedBackup_TamperedHeader_IsRejected()
    {
        var data = BackupCrypto.Encrypt("{\"app\":\"tikibprecord\"}"u8.ToArray(), "pw", 100_000);
        data[12] ^= 0xFF; // salt 변조

        Assert.Equal(BackupErrorKind.WrongPassword, Assert.Throws<BackupException>(() => BackupCrypto.Decrypt(data, "pw")).Kind);
    }

    [Fact]
    public async Task Preview_ShowsCountsAndPeriod()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);
        await SeedAsync(c);

        var preview = c.UseCase.Read((await c.UseCase.CreateBackupAsync(null)).Content, null).Preview;

        Assert.Equal((3, 1), (preview.BpCount, preview.GlucoseCount));
        Assert.Equal(new DateTime(2025, 1, 3, 7, 10, 0), preview.From);
        Assert.Equal(new DateTime(2026, 12, 10, 21, 0, 0), preview.To);
    }

    [Fact]
    public async Task Csv_HasBom_EscapesCommasQuotes_AndBlocksFormulas()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);
        await SeedAsync(c);

        var file = await c.UseCase.CreateCsvAsync();
        var text = Encoding.UTF8.GetString(file.Content);

        Assert.Equal("tikibprecord_20261211.csv", file.FileName);
        Assert.Equal([0xEF, 0xBB, 0xBF], file.Content[..3]);
        Assert.Contains("\"약 먹기 전, \"\"두 번째\"\" 측정\"", text);
        Assert.Contains("'=SUM(A1)", text);
        Assert.Contains("혈압,2025-01-03 07:10:00,132,85,72,고혈압 전단계,,,왼팔,아침,", text);
        Assert.Contains("혈당,2026-12-10 07:00:00,,,,,105,공복", text);
    }

    [Fact]
    public async Task Status_RemindsAfterDays_OrNewRecords()
    {
        await using var db = await TestDatabase.CreateAsync();
        var c = Create(db);

        Assert.False((await c.UseCase.GetStatusAsync()).ShowReminder);   // 기록 없음

        await c.Bp.AddAsync(new BpRecord { MeasuredAt = new DateTime(2026, 12, 11, 8, 0, 0), Systolic = 120, Diastolic = 80 });
        Assert.False((await c.UseCase.GetStatusAsync()).ShowReminder);   // 백업 안 했지만 방금 기록함

        db.Clock.Advance(TimeSpan.FromDays(14));
        var status = await c.UseCase.GetStatusAsync();
        Assert.True(status.ShowReminder);
        Assert.Null(status.LastBackupAt);
        Assert.Equal(14, status.DaysSinceBackup);

        await c.UseCase.MarkBackupCompletedAsync(db.Clock.GetLocalNow().DateTime);
        Assert.False((await c.UseCase.GetStatusAsync()).ShowReminder);

        await c.Settings.SetAsync(SettingKeys.BackupRemindCount, "2");
        db.Clock.Advance(TimeSpan.FromMinutes(1));
        await c.Bp.AddAsync(new BpRecord { MeasuredAt = new DateTime(2026, 12, 25, 8, 0, 0), Systolic = 120, Diastolic = 80 });
        await c.Glucose.AddAsync(new GlucoseRecord { MeasuredAt = new DateTime(2026, 12, 25, 8, 0, 0), Glucose = 100, Timing = GlucoseTiming.Random });
        status = await c.UseCase.GetStatusAsync();
        Assert.True(status.ShowReminder);
        Assert.Equal(2, status.NewRecordsSinceBackup);
    }

    [Fact]
    public async Task Import_SetsLastBackupToFileTime_SoBannerDoesNotFireForRestoredRows()
    {
        await using var source = await TestDatabase.CreateAsync();
        var s = Create(source);
        await SeedAsync(s);
        var file = await s.UseCase.CreateBackupAsync(null);

        await using var target = await TestDatabase.CreateAsync();
        var t = Create(target);
        target.Clock.Advance(TimeSpan.FromDays(1));
        await t.UseCase.ImportAsync(t.UseCase.Read(file.Content, null), ImportMode.Merge);
        var status = await t.UseCase.GetStatusAsync();

        Assert.Equal(new DateTime(2026, 12, 11, 8, 30, 15), status.LastBackupAt);
        Assert.Equal(0, status.NewRecordsSinceBackup);
        Assert.False(status.ShowReminder);
    }
}
