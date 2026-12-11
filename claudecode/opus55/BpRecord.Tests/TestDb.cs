using BpRecord.Core.Data;
using BpRecord.Core.Repositories;
using BpRecord.Core.Services;

namespace BpRecord.Tests;

/// <summary>테스트마다 임시 파일 DB 를 만들고 끝나면 지운다.</summary>
public sealed class TestDb : IAsyncDisposable
{
    public string Dir { get; } = Path.Combine(Path.GetTempPath(), "bprecord_tests", Guid.NewGuid().ToString("N"));
    public AppDatabase Db { get; }
    public BpRepository Bp { get; }
    public GlucoseRepository Glucose { get; }
    public SettingsRepository Settings { get; }
    public BackupService Backup { get; }

    public TestDb()
    {
        Directory.CreateDirectory(Dir);
        Db = new AppDatabase(Path.Combine(Dir, "bprecord.db3"));
        Bp = new BpRepository(Db);
        Glucose = new GlucoseRepository(Db);
        Settings = new SettingsRepository(Db);
        Backup = new BackupService(Db, Bp, Glucose, Settings);
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        try { Directory.Delete(Dir, recursive: true); } catch (IOException) { /* 정리 실패는 무시 */ }
    }
}
