using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Application.Interfaces;

namespace tikibprecord.Infrastructure.Persistence;

/// <summary>DB 파일이 없으면 만들고, 적용되지 않은 마이그레이션을 순서대로 적용한다.</summary>
public sealed class DatabaseInitializer(IDbContextFactory<AppDbContext> dbFactory) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct);
    }
}
