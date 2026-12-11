namespace TikiBp.Application.Interfaces;

/// <summary>
/// 플랫폼별 파일 내보내기(공유/저장) 및 JSON 파일 선택 추상화
/// </summary>
public interface IFileTransferService
{
    Task ShareTextFileAsync(
        string fileName,
        string content,
        string mimeType,
        string title,
        CancellationToken ct = default);

    Task<string?> PickJsonFileContentAsync(CancellationToken ct = default);
}
