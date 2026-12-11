using tikibprecord.Core.Application.Interfaces;

namespace tikibprecord.Services;

/// <summary>
/// 전체 교체 직전 자동 백업을 앱 전용 저장소에 둔다 (Android 클라우드 백업 대상 아님).
/// 최근 3개만 남긴다.
/// </summary>
public sealed class InternalBackupStore : IInternalBackupStore
{
    private const int KeepCount = 3;

    public static string Directory => Path.Combine(FileSystem.AppDataDirectory, "internal_backups");

    public async Task SaveAsync(string fileName, byte[] content, CancellationToken ct = default)
    {
        System.IO.Directory.CreateDirectory(Directory);
        await File.WriteAllBytesAsync(Path.Combine(Directory, fileName), content, ct);

        foreach (var old in new DirectoryInfo(Directory).GetFiles()
                     .OrderByDescending(f => f.CreationTimeUtc)
                     .Skip(KeepCount))
        {
            old.Delete();
        }
    }
}
