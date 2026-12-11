using System.Text;
using TikiBp.Application.Interfaces;

namespace TikiBp.Presentation.Services;

/// <summary>
/// Android Share API 및 FilePicker를 이용한 오프라인 파일 내보내기/불러오기 서비스
/// </summary>
public sealed class MauiFileTransferService : IFileTransferService
{
    public async Task ShareTextFileAsync(
        string fileName,
        string content,
        string mimeType,
        string title,
        CancellationToken ct = default)
    {
        var tempPath = Path.Combine(FileSystem.CacheDirectory, fileName);
        await File.WriteAllTextAsync(tempPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), ct);

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = title,
                File = new ShareFile(tempPath, mimeType)
            });
        });
    }

    public async Task<string?> PickJsonFileContentAsync(CancellationToken ct = default)
    {
        var jsonFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            { DevicePlatform.Android, ["application/json", "text/plain", "*/*"] },
            { DevicePlatform.WinUI, [".json"] },
            { DevicePlatform.iOS, ["public.json"] },
            { DevicePlatform.MacCatalyst, ["public.json"] }
        });

        var result = await MainThread.InvokeOnMainThreadAsync(async () =>
            await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "복원할 JSON 백업 파일을 선택하세요",
                FileTypes = jsonFileType
            }));

        if (result is null)
        {
            return null;
        }

        await using var stream = await result.OpenReadAsync();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return await reader.ReadToEndAsync(ct);
    }
}
