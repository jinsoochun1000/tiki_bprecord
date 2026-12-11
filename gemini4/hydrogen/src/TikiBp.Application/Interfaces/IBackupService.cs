namespace TikiBp.Application.Interfaces;

public enum ImportMode
{
    /// <summary>기존 데이터 덮어쓰기</summary>
    Overwrite = 0,

    /// <summary>중복 제외 병합(Merge)</summary>
    MergeSkipDuplicates = 1
}

public sealed record BackupImportResult(
    int TotalInFile,
    int ImportedCount,
    int SkippedCount);

public interface IBackupService
{
    Task<string> ExportToJsonAsync(CancellationToken ct = default);
    Task<string> ExportToCsvAsync(CancellationToken ct = default);
    Task<BackupImportResult> ImportFromJsonAsync(string jsonContent, ImportMode mode, CancellationToken ct = default);
}
