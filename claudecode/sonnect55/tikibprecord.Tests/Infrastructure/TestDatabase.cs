using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using tikibprecord.Infrastructure.Persistence;

namespace tikibprecord.Tests.Infrastructure;

/// <summary>테스트마다 임시 SQLite 파일을 만들고 마이그레이션을 적용한다.</summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"tikibprecord_test_{Guid.NewGuid():N}.db3");

    public TestDatabase()
    {
        Factory = new TestDbContextFactory(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_path};Pooling=False")
            .AddInterceptors(new AuditSaveChangesInterceptor(Clock))
            .Options);
    }

    public FakeTimeProvider Clock { get; } = new(new DateTime(2026, 12, 11, 8, 30, 15));

    public IDbContextFactory<AppDbContext> Factory { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        var db = new TestDatabase();
        await new DatabaseInitializer(db.Factory).InitializeAsync();
        return db;
    }

    /// <summary>EF 를 거치지 않고 DB 에 저장된 원본 값을 읽는다.</summary>
    public async Task<object?> ScalarAsync(string sql)
    {
        await using var conn = new SqliteConnection($"Data Source={_path};Pooling=False");
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return await cmd.ExecuteScalarAsync();
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
        return ValueTask.CompletedTask;
    }

    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }
}

/// <summary>현재 로컬 시각을 고정·이동할 수 있는 TimeProvider</summary>
public sealed class FakeTimeProvider(DateTime localNow) : TimeProvider
{
    private DateTime _localNow = localNow;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => new(_localNow, TimeSpan.Zero);

    public void Advance(TimeSpan by) => _localNow += by;
}
