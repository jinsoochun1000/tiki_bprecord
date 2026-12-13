using System.Globalization;
using tikibprecord.Core.Application.Backup;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Constants;

namespace tikibprecord.Core.Application.UseCases;

public sealed class BackupUseCase(
    IBackupRepository backup,
    IBpRecordRepository bpRecords,
    IGlucoseRecordRepository glucoseRecords,
    IAppSettingRepository settings,
    IInternalBackupStore internalStore,
    TimeProvider timeProvider) : IBackupUseCase
{
    private const int DefaultRemindDays = 14;
    private const int DefaultRemindCount = 50;

    private DateTime Now
    {
        get
        {
            var n = timeProvider.GetLocalNow().DateTime;
            return new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, n.Second);
        }
    }

    public async Task<BackupFile> CreateBackupAsync(string? password, CancellationToken ct = default)
    {
        var now = Now;
        var json = await BuildJsonAsync(now, ct);
        if (string.IsNullOrEmpty(password))
        {
            return new BackupFile(BackupFormat.JsonFileName(now), BackupFormat.JsonMime, json, now);
        }

        // PBKDF2 는 수십만 번 반복하므로 UI 스레드를 막지 않게 한다
        var encrypted = await Task.Run(() => BackupCrypto.Encrypt(json, password), ct);
        return new BackupFile(BackupFormat.EncryptedFileName(now), BackupFormat.EncryptedMime, encrypted, now);
    }

    public async Task<BackupFile> CreateCsvAsync(CancellationToken ct = default)
    {
        var now = Now;
        var csv = BackupConverter.ToCsv(await backup.GetAllBpAsync(ct), await backup.GetAllGlucoseAsync(ct));
        return new BackupFile(BackupFormat.CsvFileName(now), BackupFormat.CsvMime, csv, now);
    }

    public Task MarkBackupCompletedAsync(DateTime backupAt, CancellationToken ct = default) =>
        settings.SetAsync(SettingKeys.LastBackupAt, BackupConverter.Format(backupAt), ct);

    public LoadedBackup Read(byte[] content, string? password)
    {
        var document = BackupConverter.Parse(content, password);
        BackupConverter.ToEntities(document); // 미리보기 전에 모든 행을 검증한다
        return new LoadedBackup(document, BackupConverter.Preview(document));
    }

    public async Task<ImportResult> ImportAsync(LoadedBackup loaded, ImportMode mode, CancellationToken ct = default)
    {
        var (bp, glucose) = BackupConverter.ToEntities(loaded.Document);

        if (mode == ImportMode.Replace)
        {
            var now = Now;
            await internalStore.SaveAsync($"before_replace_{now:yyyyMMdd_HHmmss}.json", await BuildJsonAsync(now, ct), ct);
        }

        // 설정은 전체 교체일 때만 파일 값으로 되살린다
        var restoredSettings = mode == ImportMode.Replace ? loaded.Document.Settings : null;
        var result = await backup.ImportAsync(bp, glucose, restoredSettings, mode, ct);

        // 가져온 파일 시점까지는 백업이 있는 것으로 본다
        if (loaded.Preview.ExportedAt is { } exportedAt)
        {
            var last = BackupConverter.ParseDateTime(await settings.GetAsync(SettingKeys.LastBackupAt, ct));
            if (last is null || exportedAt > last)
            {
                await MarkBackupCompletedAsync(exportedAt, ct);
            }
        }

        return result;
    }

    public async Task<BackupStatus> GetStatusAsync(CancellationToken ct = default)
    {
        var all = await settings.GetAllAsync(ct);
        var remindDays = ReadInt(all, SettingKeys.BackupRemindDays, DefaultRemindDays);
        var remindCount = ReadInt(all, SettingKeys.BackupRemindCount, DefaultRemindCount);
        var lastBackupAt = BackupConverter.ParseDateTime(all.GetValueOrDefault(SettingKeys.LastBackupAt));

        var total = await bpRecords.CountAsync(ct) + await glucoseRecords.CountAsync(ct);
        if (total == 0)
        {
            return new BackupStatus(lastBackupAt, 0, 0, 0, false);
        }

        // 한 번도 백업하지 않았으면 첫 기록을 만든 때부터 센다
        var reference = lastBackupAt ?? await backup.GetEarliestCreatedAtAsync(ct) ?? Now;
        var newCount = lastBackupAt is { } last
            ? await bpRecords.CountCreatedSinceAsync(last, ct) + await glucoseRecords.CountCreatedSinceAsync(last, ct)
            : total;
        var days = Math.Max(0, (Now.Date - reference.Date).Days);
        var show = (remindDays > 0 && days >= remindDays) || (remindCount > 0 && newCount >= remindCount);

        return new BackupStatus(lastBackupAt, days, newCount, total, show);
    }

    private async Task<byte[]> BuildJsonAsync(DateTime now, CancellationToken ct)
    {
        var document = BackupConverter.ToDocument(
            await backup.GetAllBpAsync(ct),
            await backup.GetAllGlucoseAsync(ct),
            await settings.GetAllAsync(ct),
            now);
        return BackupConverter.Serialize(document);
    }

    private static int ReadInt(IReadOnlyDictionary<string, string?> all, string key, int fallback) =>
        int.TryParse(all.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;
}
