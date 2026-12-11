using tikibprecord.Core.Application.Backup;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Application.UseCases;

namespace tikibprecord.ViewModels;

/// <summary>백업·복원 화면 상태</summary>
public sealed class BackupViewModel(IBackupUseCase useCase, IFileService files)
{
    private byte[]? _pickedContent;

    public BackupStatus? Status { get; private set; }

    public bool EncryptExport { get; set; }

    public bool IsBusy { get; private set; }

    public string? PickedFileName { get; private set; }

    public LoadedBackup? Loaded { get; private set; }

    public ImportMode Mode { get; set; } = ImportMode.Merge;

    public ImportResult? LastImport { get; private set; }

    public async Task LoadStatusAsync() => Status = await useCase.GetStatusAsync();

    /// <summary>백업 파일을 만들고 사용자가 고른 위치에 저장한다. 취소하면 false.</summary>
    public Task<bool> ExportBackupAsync(string? password) => RunAsync(async () =>
    {
        var file = await useCase.CreateBackupAsync(password);
        if (!await files.SaveAsync(file.FileName, file.MimeType, file.Content))
        {
            return false;
        }
        await useCase.MarkBackupCompletedAsync(file.CreatedAt);
        Status = await useCase.GetStatusAsync();
        return true;
    });

    public Task<bool> ExportCsvAsync() => RunAsync(async () =>
    {
        var file = await useCase.CreateCsvAsync();
        return await files.SaveAsync(file.FileName, file.MimeType, file.Content);
    });

    /// <summary>파일을 고른다. 취소하면 false. 내용은 <see cref="ReadPickedAsync"/> 로 검증한다.</summary>
    public Task<bool> PickAsync() => RunAsync(async () =>
    {
        ClearImport();
        var picked = await files.PickAsync();
        if (picked is null)
        {
            return false;
        }
        PickedFileName = picked.FileName;
        _pickedContent = picked.Content;
        return true;
    });

    public bool PickedIsEncrypted => _pickedContent is { } c && BackupCrypto.IsEncrypted(c);

    /// <summary>고른 파일을 검증하고 미리보기를 만든다. 오류는 <see cref="BackupException"/>.</summary>
    public Task ReadPickedAsync(string? password) => RunAsync(async () =>
    {
        var content = _pickedContent ?? throw new InvalidOperationException("파일을 먼저 고르세요.");
        Loaded = await Task.Run(() => useCase.Read(content, password));
        Mode = ImportMode.Merge;
        return true;
    });

    public Task<bool> ImportAsync() => RunAsync(async () =>
    {
        var loaded = Loaded ?? throw new InvalidOperationException("파일을 먼저 고르세요.");
        LastImport = await useCase.ImportAsync(loaded, Mode);
        Loaded = null;
        _pickedContent = null;
        Status = await useCase.GetStatusAsync();
        return true;
    });

    public void ClearImport()
    {
        Loaded = null;
        PickedFileName = null;
        _pickedContent = null;
        LastImport = null;
    }

    private async Task<bool> RunAsync(Func<Task<bool>> action)
    {
        IsBusy = true;
        try
        {
            return await action();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
