using BpRecord.Core.Common;
using BpRecord.Core.Data;
using BpRecord.Core.Models;
using BpRecord.Core.Repositories;
using SQLite;

namespace BpRecord.Core.Services;

public enum ImportMode { Merge, Replace }

public sealed record ImportResult(int Added, int Skipped, string? AutoBackupPath);

public sealed record AutoBackupInfo(string Path, string FileName, DateTime CreatedAt);

/// <summary>
/// Export / Import (Rules §7). 파일 저장·선택(FileSaver/FilePicker)은 앱 계층이 담당하고,
/// 여기서는 바이트 생성과 DB 반영만 한다.
/// </summary>
public sealed class BackupService(
    AppDatabase db,
    IBpRepository bpRepo,
    IGlucoseRepository glucoseRepo,
    ISettingsRepository settings)
{
    public const string AutoBackupFolderName = "auto_backup";

    public async Task<BackupDocument> CreateDocumentAsync(DateTime now)
    {
        var bp = await bpRepo.GetRangeAsync(null, null);
        var gl = await glucoseRepo.GetRangeAsync(null, null);
        var all = await settings.GetAllAsync();

        // 저장은 측정일시 오름차순 (사람이 읽기 쉽게)
        bp.Reverse();
        gl.Reverse();

        return new BackupDocument
        {
            App = BackupDocument.AppName,
            SchemaVersion = BackupDocument.CurrentSchemaVersion,
            ExportedAt = DbTime.ToDb(now),
            Counts = new BackupCounts { Bp = bp.Count, Glucose = gl.Count },
            BpRecords = bp.Select(BpRecordDto.From).ToList(),
            GlucoseRecords = gl.Select(GlucoseRecordDto.From).ToList(),
            Settings = all.Where(kv => !SettingKeys.NotExported.Contains(kv.Key)).ToDictionary(),
        };
    }

    public async Task<byte[]> ExportJsonAsync(DateTime now, string? password)
    {
        var bytes = BackupCodec.ToJsonBytes(await CreateDocumentAsync(now));
        return string.IsNullOrEmpty(password) ? bytes : BackupCodec.Encrypt(bytes, password);
    }

    public async Task<byte[]> ExportCsvAsync()
    {
        var bp = await bpRepo.GetRangeAsync(null, null);
        var gl = await glucoseRepo.GetRangeAsync(null, null);
        return BackupCodec.ToCsvBytes(bp, gl);
    }

    /// <summary>JSON 백업 저장 성공 후 호출 (CSV 는 복원용이 아니므로 호출하지 않는다).</summary>
    public Task MarkBackedUpAsync(DateTime now) => settings.SetAsync(SettingKeys.LastBackupAt, DbTime.ToDb(now));

    public async Task<BackupReminder> GetReminderAsync(DateTime now)
    {
        var last = await settings.GetAsync(SettingKeys.LastBackupAt);
        var days = int.TryParse(await settings.GetAsync(SettingKeys.BackupRemindDays), out var d) && d > 0
            ? d : BackupDefaults.RemindDays;

        int newCount;
        string? oldest = null;
        if (DbTime.TryParse(last, out _))
        {
            newCount = await bpRepo.CountCreatedAfterAsync(last!) + await glucoseRepo.CountCreatedAfterAsync(last!);
        }
        else
        {
            newCount = await bpRepo.CountAsync() + await glucoseRepo.CountAsync();
            var a = await bpRepo.GetOldestCreatedAtAsync();
            var b = await glucoseRepo.GetOldestCreatedAtAsync();
            oldest = new[] { a, b }.Where(x => x is not null).Order(StringComparer.Ordinal).FirstOrDefault();
        }
        return BackupReminderPolicy.Evaluate(last, oldest, newCount, days, now);
    }

    /// <summary>
    /// 검증된 문서를 단일 트랜잭션으로 반영한다. 한 건이라도 실패하면 전체 롤백.
    /// Replace 모드는 반영 직전 현재 DB 를 autoBackupDir 에 JSON 으로 저장한다.
    /// </summary>
    public async Task<ImportResult> ImportAsync(BackupDocument doc, ImportMode mode, string? autoBackupDir, DateTime now)
    {
        // 다시 검증 (호출자가 Parse 를 거치지 않았을 수도 있으므로)
        doc.BpRecords ??= [];
        doc.GlucoseRecords ??= [];
        doc.Settings ??= [];
        var errors = BackupCodec.Validate(doc);
        if (errors.Count > 0) throw new BackupValidationException(errors);

        string? autoPath = null;
        if (mode == ImportMode.Replace && autoBackupDir is not null)
            autoPath = await WriteAutoBackupAsync(autoBackupDir, now);

        var conn = await db.GetConnectionAsync();
        int added = 0, skipped = 0;
        await conn.RunInTransactionAsync(c =>
        {
            added = 0;
            skipped = 0;
            if (mode == ImportMode.Replace)
            {
                c.Execute("DELETE FROM BP_RECORD");
                c.Execute("DELETE FROM GLUCOSE_RECORD");
            }

            // 병합: 같은 키가 DB 에 있는 개수만큼만 건너뛴다(파일 안의 정상적인 동일값 연속 측정은 보존).
            var bpBudget = mode == ImportMode.Merge
                ? CountKeys(c.Query<BpReading>($"SELECT {BpRepository.SelectColumns} FROM BP_RECORD").Select(BpKey))
                : [];
            var glBudget = mode == ImportMode.Merge
                ? CountKeys(c.Query<GlucoseReading>($"SELECT {GlucoseRepository.SelectColumns} FROM GLUCOSE_RECORD").Select(GlucoseKey))
                : [];

            for (var i = 0; i < doc.BpRecords.Count; i++)
            {
                var r = doc.BpRecords[i].ToReading();
                if (TryConsume(bpBudget, BpKey(r))) { skipped++; continue; }
                Guard(() => BpRepository.Insert(c, r, keepIdentity: false, preserveTimestamps: true), $"혈압 {i + 1}번째 기록");
                added++;
            }
            for (var i = 0; i < doc.GlucoseRecords.Count; i++)
            {
                var r = doc.GlucoseRecords[i].ToReading();
                if (TryConsume(glBudget, GlucoseKey(r))) { skipped++; continue; }
                Guard(() => GlucoseRepository.Insert(c, r, keepIdentity: false, preserveTimestamps: true), $"혈당 {i + 1}번째 기록");
                added++;
            }

            foreach (var (key, value) in doc.Settings)
            {
                if (SettingKeys.NotExported.Contains(key)) continue;
                if (mode == ImportMode.Replace)
                    SettingsRepository.Set(c, key, value);
                else
                    c.Execute("INSERT OR IGNORE INTO APP_SETTING (SETTING_KEY, SETTING_VALUE) VALUES (?, ?)", key, value);
            }
        });

        return new ImportResult(added, skipped, autoPath);
    }

    internal static string BpKey(BpReading r) => $"{r.MeasuredAt}|{r.Systolic}|{r.Diastolic}|{r.Pulse}";
    internal static string GlucoseKey(GlucoseReading r) => $"{r.MeasuredAt}|{r.Glucose}";

    private static Dictionary<string, int> CountKeys(IEnumerable<string> keys)
    {
        var d = new Dictionary<string, int>();
        foreach (var k in keys) d[k] = d.GetValueOrDefault(k) + 1;
        return d;
    }

    private static bool TryConsume(Dictionary<string, int> budget, string key)
    {
        if (!budget.TryGetValue(key, out var n) || n == 0) return false;
        budget[key] = n - 1;
        return true;
    }

    private static void Guard(Action action, string where)
    {
        try { action(); }
        catch (SQLiteException ex)
        {
            throw new UserFacingException($"{where}을(를) 저장하지 못해 복원을 취소했습니다.", ex);
        }
    }

    // ---------------------------------------------------------------- 자동 임시 백업

    public async Task<string> WriteAutoBackupAsync(string dir, DateTime now)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"before_replace_{now:yyyyMMdd_HHmmss}.json");
        var bytes = BackupCodec.ToJsonBytes(await CreateDocumentAsync(now));
        await File.WriteAllBytesAsync(path, bytes);

        foreach (var old in ListAutoBackups(dir).Skip(BackupDefaults.AutoBackupKeepCount))
            File.Delete(old.Path);
        return path;
    }

    public static IReadOnlyList<AutoBackupInfo> ListAutoBackups(string dir)
    {
        if (!Directory.Exists(dir)) return [];
        return new DirectoryInfo(dir).GetFiles("before_replace_*.json")
            .OrderByDescending(f => f.Name, StringComparer.Ordinal)
            .Select(f => new AutoBackupInfo(f.FullName, f.Name, f.LastWriteTime))
            .ToList();
    }
}
