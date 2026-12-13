using tikibprecord.Core.Application.Interfaces;

namespace tikibprecord.Services;

/// <summary>사용자가 위치를 직접 고르는 파일 저장·열기. 앱이 임의 위치에 쓰지 않는다.</summary>
public sealed class FileService : IFileService
{
    /// <summary>백업 파일로 보기에 지나치게 큰 파일은 읽지 않는다.</summary>
    private const long MaxPickBytes = 50L * 1024 * 1024;

    public async Task<bool> SaveAsync(string fileName, string mimeType, byte[] content, CancellationToken ct = default)
    {
#if ANDROID
        return await Platforms.Android.AndroidDocumentSaver.SaveAsync(fileName, mimeType, content, ct);
#elif WINDOWS
        var picker = new global::Windows.Storage.Pickers.FileSavePicker
        {
            SuggestedFileName = Path.GetFileNameWithoutExtension(fileName),
        };
        var extension = Path.GetExtension(fileName);
        picker.FileTypeChoices.Add(extension.TrimStart('.').ToUpperInvariant(), [extension]);
        var window = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as MauiWinUIWindow
            ?? throw new InvalidOperationException("화면이 준비되지 않았습니다.");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, window.WindowHandle);
        var file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return false;
        }
        await global::Windows.Storage.FileIO.WriteBytesAsync(file, content);
        return true;
#else
        // iOS: 임시 파일을 만든 뒤 공유 시트에서 "파일에 저장"을 고르게 한다
        var path = Path.Combine(FileSystem.CacheDirectory, fileName);
        await File.WriteAllBytesAsync(path, content, ct);
        await Share.Default.RequestAsync(new ShareFileRequest(fileName, new ShareFile(path, mimeType)));
        return true;
#endif
    }

    public async Task<PickedFile?> PickAsync(CancellationToken ct = default)
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "백업 파일 선택" });
        if (result is null)
        {
            return null;
        }

        await using var stream = await result.OpenReadAsync();
        if (stream.CanSeek && stream.Length > MaxPickBytes)
        {
            throw new IOException("파일이 너무 큽니다.");
        }
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory, ct);
        return new PickedFile(result.FileName, memory.ToArray());
    }
}
