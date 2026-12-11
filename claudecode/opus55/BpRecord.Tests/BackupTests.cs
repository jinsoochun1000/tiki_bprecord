using System.Text;
using BpRecord.Core.Common;
using BpRecord.Core.Models;
using BpRecord.Core.Services;

namespace BpRecord.Tests;

public class BackupTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 5, 30, 0);

    private static async Task SeedAsync(TestDb t)
    {
        await t.Bp.InsertAsync(new BpReading { MeasuredAt = "2025-01-03 07:10:00", Systolic = 132, Diastolic = 85, Pulse = 72, Arm = "L", TimeTag = "아침", Memo = "약 먹기 전, \"두통\"" });
        await t.Bp.InsertAsync(new BpReading { MeasuredAt = "2025-01-03 21:00:00", Systolic = 125, Diastolic = 78 });
        // 같은 분·같은 값 연속 측정 (정상적인 중복)
        await t.Bp.InsertAsync(new BpReading { MeasuredAt = "2025-01-04 07:00:00", Systolic = 140, Diastolic = 90, Pulse = 70 });
        await t.Bp.InsertAsync(new BpReading { MeasuredAt = "2025-01-04 07:00:00", Systolic = 140, Diastolic = 90, Pulse = 70 });
        await t.Glucose.InsertAsync(new GlucoseReading { MeasuredAt = "2025-01-03 06:50:00", Glucose = 101, Timing = GlucoseTimings.Fasting, Memo = "=SUM(A1)" });
        await t.Settings.SetAsync(SettingKeys.BackupRemindDays, "7");
        await t.Settings.SetAsync(SettingKeys.LastBackupAt, "2025-01-01 00:00:00");
    }

    private static async Task<List<string>> SnapshotAsync(TestDb t)
    {
        var bp = (await t.Bp.GetRangeAsync(null, null))
            .Select(r => $"BP|{r.MeasuredAt}|{r.Systolic}|{r.Diastolic}|{r.Pulse}|{r.Arm}|{r.TimeTag}|{r.Memo}|{r.CreatedAt}");
        var gl = (await t.Glucose.GetRangeAsync(null, null))
            .Select(r => $"GL|{r.MeasuredAt}|{r.Glucose}|{r.Timing}|{r.Memo}|{r.CreatedAt}");
        return bp.Concat(gl).Order(StringComparer.Ordinal).ToList();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("비밀번호1234")]
    public async Task Export_import_round_trip_is_identical(string? password)
    {
        await using var src = new TestDb();
        await SeedAsync(src);
        var bytes = await src.Backup.ExportJsonAsync(Now, password);

        // 앱 삭제 → 재설치 상황: 빈 DB 에 복원
        await using var dst = new TestDb();
        var doc = BackupCodec.Parse(bytes, password);
        var preview = BackupCodec.Preview(doc);
        Assert.Equal((4, 1, "2025-01-03", "2025-01-04"), (preview.BpCount, preview.GlucoseCount, preview.From, preview.To));

        var result = await dst.Backup.ImportAsync(doc, ImportMode.Merge, null, Now);
        Assert.Equal(5, result.Added);
        Assert.Equal(0, result.Skipped);
        Assert.Equal(await SnapshotAsync(src), await SnapshotAsync(dst));
        Assert.Equal("7", await dst.Settings.GetAsync(SettingKeys.BackupRemindDays));
        Assert.Null(await dst.Settings.GetAsync(SettingKeys.LastBackupAt)); // 기기별 상태는 복원 안 함
    }

    [Fact]
    public async Task Json_has_rule_shape_and_readable_korean()
    {
        await using var t = new TestDb();
        await SeedAsync(t);
        var json = Encoding.UTF8.GetString(await t.Backup.ExportJsonAsync(Now, null));
        Assert.Contains("\"app\": \"BpRecord\"", json);
        Assert.Contains("\"schemaVersion\": 1", json);
        Assert.Contains("\"exportedAt\": \"2026-12-11 05:30:00\"", json);
        Assert.Contains("\"bp\": 4", json);
        Assert.Contains("\"timeTag\": \"아침\"", json);
    }

    [Fact]
    public async Task Merge_skips_duplicates_and_is_idempotent()
    {
        await using var t = new TestDb();
        await SeedAsync(t);
        var doc = BackupCodec.Parse(await t.Backup.ExportJsonAsync(Now, null), null);

        var r1 = await t.Backup.ImportAsync(doc, ImportMode.Merge, null, Now);
        Assert.Equal((0, 5), (r1.Added, r1.Skipped));
        Assert.Equal(4, await t.Bp.CountAsync());

        // 새 기록 1건 추가된 백업 → 1건만 추가
        doc.BpRecords!.Add(new BpRecordDto { MeasuredAt = "2025-02-01 07:00:00", Systolic = 118, Diastolic = 76 });
        var r2 = await t.Backup.ImportAsync(doc, ImportMode.Merge, null, Now);
        Assert.Equal((1, 5), (r2.Added, r2.Skipped));
        Assert.Equal(5, await t.Bp.CountAsync());
    }

    [Fact]
    public async Task Merge_keeps_in_file_duplicates_beyond_db_count()
    {
        await using var t = new TestDb();
        await t.Bp.InsertAsync(new BpReading { MeasuredAt = "2025-01-04 07:00:00", Systolic = 140, Diastolic = 90, Pulse = 70 });
        var doc = new BackupDocument
        {
            App = "BpRecord", SchemaVersion = 1,
            BpRecords =
            [
                new() { MeasuredAt = "2025-01-04 07:00:00", Systolic = 140, Diastolic = 90, Pulse = 70 },
                new() { MeasuredAt = "2025-01-04 07:00:00", Systolic = 140, Diastolic = 90, Pulse = 70 },
            ],
        };
        var r = await t.Backup.ImportAsync(doc, ImportMode.Merge, null, Now);
        Assert.Equal((1, 1), (r.Added, r.Skipped));
        Assert.Equal(2, await t.Bp.CountAsync());
    }

    [Fact]
    public async Task Replace_deletes_existing_and_writes_auto_backup()
    {
        await using var t = new TestDb();
        await SeedAsync(t);
        var before = await SnapshotAsync(t);
        var doc = new BackupDocument
        {
            App = "BpRecord", SchemaVersion = 1,
            BpRecords = [new() { MeasuredAt = "2026-01-01 08:00:00", Systolic = 118, Diastolic = 76 }],
        };
        var autoDir = Path.Combine(t.Dir, "auto_backup");
        var r = await t.Backup.ImportAsync(doc, ImportMode.Replace, autoDir, Now);
        Assert.Equal(1, r.Added);
        Assert.Equal(1, await t.Bp.CountAsync());
        Assert.Equal(0, await t.Glucose.CountAsync());
        Assert.NotNull(r.AutoBackupPath);

        // 자동 임시 백업으로 되돌리기 가능
        var saved = BackupCodec.Parse(await File.ReadAllBytesAsync(r.AutoBackupPath), null);
        await t.Backup.ImportAsync(saved, ImportMode.Replace, null, Now);
        Assert.Equal(before, await SnapshotAsync(t));
    }

    [Fact]
    public async Task Auto_backups_are_pruned()
    {
        await using var t = new TestDb();
        var dir = Path.Combine(t.Dir, "auto_backup");
        for (var i = 0; i < 5; i++) await t.Backup.WriteAutoBackupAsync(dir, Now.AddMinutes(i));
        var list = BackupService.ListAutoBackups(dir);
        Assert.Equal(BackupDefaults.AutoBackupKeepCount, list.Count);
        Assert.Contains("053400", list[0].FileName); // 최신이 먼저
    }

    [Fact]
    public async Task Validation_failure_reports_row_and_changes_nothing()
    {
        await using var t = new TestDb();
        await SeedAsync(t);
        var before = await SnapshotAsync(t);
        var json = """
        { "app": "BpRecord", "schemaVersion": 1,
          "bpRecords": [
            { "measuredAt": "2026-01-01 08:00:00", "systolic": 120, "diastolic": 80 },
            { "measuredAt": "2026-01-01 09:00:00", "systolic": 80, "diastolic": 90 }
          ] }
        """;
        var ex = Assert.Throws<BackupValidationException>(() => BackupCodec.Parse(Encoding.UTF8.GetBytes(json), null));
        Assert.Contains("혈압 2번째 기록", ex.Message);

        // Parse 를 우회해도 ImportAsync 가 다시 검증 → 아무것도 바뀌지 않음
        var doc = new BackupDocument
        {
            App = "BpRecord", SchemaVersion = 1,
            BpRecords =
            [
                new() { MeasuredAt = "2026-01-01 08:00:00", Systolic = 120, Diastolic = 80 },
                new() { MeasuredAt = "bad", Systolic = 120, Diastolic = 80 },
            ],
        };
        await Assert.ThrowsAsync<BackupValidationException>(() => t.Backup.ImportAsync(doc, ImportMode.Replace, null, Now));
        Assert.Equal(before, await SnapshotAsync(t));
    }

    [Theory]
    [InlineData("""{ "app": "Other", "schemaVersion": 1 }""", "백업 파일이 아닙니다")]
    [InlineData("""{ "app": "BpRecord", "schemaVersion": 2 }""", "앱을 업데이트하세요")]
    [InlineData("구분,측정일시\r\n", "형식이 올바르지 않습니다")]
    public void Rejects_foreign_newer_or_csv(string content, string message)
    {
        var ex = Assert.ThrowsAny<UserFacingException>(() => BackupCodec.Parse(Encoding.UTF8.GetBytes(content), null));
        Assert.Contains(message, ex.Message);
    }

    [Fact]
    public async Task Encrypted_requires_correct_password()
    {
        await using var t = new TestDb();
        await SeedAsync(t);
        var bytes = await t.Backup.ExportJsonAsync(Now, "pw-1");
        Assert.True(BackupCodec.IsEncrypted(bytes));
        Assert.DoesNotContain("BpRecord", Encoding.UTF8.GetString(bytes));
        Assert.Throws<PasswordRequiredException>(() => BackupCodec.Parse(bytes, null));
        var ex = Assert.Throws<UserFacingException>(() => BackupCodec.Parse(bytes, "wrong"));
        Assert.Contains("비밀번호가 틀렸거나", ex.Message);

        bytes[^1] ^= 0xFF; // 변조
        Assert.Throws<UserFacingException>(() => BackupCodec.Parse(bytes, "pw-1"));
    }

    [Fact]
    public async Task Csv_has_bom_header_and_escapes()
    {
        await using var t = new TestDb();
        await SeedAsync(t);
        var bytes = await t.Backup.ExportCsvAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        var lines = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.StartsWith("구분,측정일시,수축기", lines[0]);
        Assert.Equal(6, lines.Length);
        Assert.Contains("\"약 먹기 전, \"\"두통\"\"\"", text);
        Assert.Contains("'=SUM(A1)", text); // 수식 주입 방지
        Assert.Contains("고혈압 전단계", text);
    }

    [Fact]
    public async Task Reminder_counts_new_records_after_backup()
    {
        await using var t = new TestDb();
        Assert.False((await t.Backup.GetReminderAsync(Now)).Show);
        await t.Bp.InsertAsync(new BpReading { MeasuredAt = "2026-12-11 05:00:00", Systolic = 120, Diastolic = 80 });
        await t.Backup.MarkBackedUpAsync(DateTime.Now.AddSeconds(-5));
        var r = await t.Backup.GetReminderAsync(DateTime.Now);
        Assert.False(r.Show);
        Assert.Equal(0, r.DaysSinceBackup);
    }
}
