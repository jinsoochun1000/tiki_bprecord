using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Infrastructure.Persistence;

namespace tikibprecord.Infrastructure.Repositories;

public sealed class AppSettingRepository(IDbContextFactory<AppDbContext> dbFactory) : IAppSettingRepository
{
    public async Task<string?> GetAsync(string key, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.AppSettings.AsNoTracking()
            .Where(x => x.Key == key)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, string?>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.AppSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value, ct);
    }

    public async Task SetAsync(string key, string? value, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.AppSettings.FirstOrDefaultAsync(x => x.Key == key, ct);
        if (entity is null)
        {
            db.AppSettings.Add(new AppSetting { Key = key, Value = value });
        }
        else
        {
            entity.Value = value;
        }
        await db.SaveChangesAsync(ct);
    }
}
