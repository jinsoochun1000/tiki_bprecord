namespace tikibprecord.Core.Application.Interfaces;

/// <summary>사용자가 직접 위치를 고르는 파일 저장·열기 (Android: 시스템 파일 선택기, SAF)</summary>
public interface IFileService
{
    /// <summary>저장 위치를 고르게 한 뒤 저장한다. 사용자가 취소하면 false.</summary>
    Task<bool> SaveAsync(string fileName, string mimeType, byte[] content, CancellationToken ct = default);

    /// <summary>파일을 고르게 한 뒤 내용을 읽는다. 취소하면 null.</summary>
    Task<PickedFile?> PickAsync(CancellationToken ct = default);
}

public sealed record PickedFile(string FileName, byte[] Content);

/// <summary>앱 내부 저장소의 임시 백업 (전체 교체 직전 자동 백업)</summary>
public interface IInternalBackupStore
{
    Task SaveAsync(string fileName, byte[] content, CancellationToken ct = default);
}
