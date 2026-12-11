namespace tikibprecord.Core.Application.Backup;

public static class BackupFormat
{
    public const string AppName = "tikibprecord";

    /// <summary>이 앱이 쓰는 백업 스키마 버전</summary>
    public const int CurrentSchemaVersion = 1;

    public const string JsonMime = "application/json";
    public const string EncryptedMime = "application/octet-stream";
    public const string CsvMime = "text/csv";

    public static string JsonFileName(DateTime now) => $"tikibprecord_backup_{now:yyyyMMdd_HHmm}.json";

    public static string EncryptedFileName(DateTime now) => $"tikibprecord_backup_{now:yyyyMMdd_HHmm}.bpbak";

    public static string CsvFileName(DateTime now) => $"tikibprecord_{now:yyyyMMdd}.csv";
}

/// <summary>저장할 파일 한 개</summary>
public sealed record BackupFile(string FileName, string MimeType, byte[] Content, DateTime CreatedAt);

public enum ImportMode
{
    /// <summary>병합: 같은 측정일시·값은 건너뜀 (기본)</summary>
    Merge,

    /// <summary>전체 교체: 기존 기록을 지우고 파일 내용으로 바꿈</summary>
    Replace,
}

public sealed record ImportPreview(int BpCount, int GlucoseCount, DateTime? From, DateTime? To, DateTime? ExportedAt);

public sealed record ImportResult(int Added, int Skipped);

public enum BackupErrorKind
{
    InvalidFormat,
    WrongApp,
    NewerVersion,
    PasswordRequired,
    WrongPassword,
    InvalidRows,
}

/// <summary>사용자에게 그대로 보여 줄 한국어 메시지를 가진 백업 오류</summary>
public sealed class BackupException(BackupErrorKind kind, string message) : Exception(message)
{
    public BackupErrorKind Kind { get; } = kind;
}
