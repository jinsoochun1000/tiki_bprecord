using Microsoft.EntityFrameworkCore;

namespace TikiBp.Infrastructure.Persistence;

/// <summary>
/// SQLite 데이터베이스 초기화 및 WAL(Write-Ahead Logging) 모드 활성화
/// </summary>
public sealed class DatabaseInitializer(IDbContextFactory<HealthDbContext> contextFactory)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        await context.Database.EnsureCreatedAsync(ct);

        // SQLite WAL 모드 활성화 (동시 읽기/쓰기 성능 및 앱 강제 종료 시 데이터 안정성 확보)
        await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct);
        await context.Database.ExecuteSqlRawAsync("PRAGMA synchronous=NORMAL;", ct);
    }
}
