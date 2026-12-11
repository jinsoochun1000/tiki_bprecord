using tikibprecord.Core.Application.Backup;

namespace tikibprecord.Core.Application.UseCases;

public interface IBackupUseCase
{
    /// <summary>복원용 JSON 백업. password 가 있으면 암호화(.bpbak).</summary>
    Task<BackupFile> CreateBackupAsync(string? password, CancellationToken ct = default);

    /// <summary>보기용 CSV (복원 불가)</summary>
    Task<BackupFile> CreateCsvAsync(CancellationToken ct = default);

    /// <summary>파일 저장에 성공한 뒤 호출: 마지막 백업 시각 갱신</summary>
    Task MarkBackupCompletedAsync(DateTime backupAt, CancellationToken ct = default);

    /// <summary>파일을 읽고 검증해 미리보기를 만든다. 오류는 <see cref="BackupException"/>.</summary>
    LoadedBackup Read(byte[] content, string? password);

    /// <summary>가져오기. 전체 교체면 직전에 현재 데이터를 앱 내부에 자동 백업한다.</summary>
    Task<ImportResult> ImportAsync(LoadedBackup backup, ImportMode mode, CancellationToken ct = default);

    Task<BackupStatus> GetStatusAsync(CancellationToken ct = default);
}

public sealed record LoadedBackup(BackupDocument Document, ImportPreview Preview);

/// <summary>백업 배너·설정 화면 표시용 상태</summary>
public sealed record BackupStatus(
    DateTime? LastBackupAt,
    int DaysSinceBackup,
    int NewRecordsSinceBackup,
    int TotalRecords,
    bool ShowReminder);
