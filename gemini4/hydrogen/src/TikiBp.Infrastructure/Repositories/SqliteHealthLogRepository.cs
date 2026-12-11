using Microsoft.EntityFrameworkCore;
using TikiBp.Application.Interfaces;
using TikiBp.Domain.Entities;
using TikiBp.Infrastructure.Persistence;

namespace TikiBp.Infrastructure.Repositories;

public sealed class SqliteHealthLogRepository(IDbContextFactory<HealthDbContext> contextFactory)
    : IHealthLogRepository
{
    public async Task<IReadOnlyList<HealthLog>> GetRecentLogsAsync(int limit = 50, CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        return await context.HealthLogs
            .AsNoTracking()
            .OrderByDescending(x => x.MeasureDt)
            .ThenByDescending(x => x.CreatedDt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<HealthLog>> GetLogsByPeriodAsync(DateTime fromDt, DateTime toDt, CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        return await context.HealthLogs
            .AsNoTracking()
            .Where(x => x.MeasureDt >= fromDt && x.MeasureDt <= toDt)
            .OrderBy(x => x.MeasureDt)
            .ToListAsync(ct);
    }

    public async Task<HealthLog?> GetByIdAsync(Guid logId, CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        return await context.HealthLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.LogId == logId, ct);
    }

    public async Task AddAsync(HealthLog log, CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        context.HealthLogs.Add(log);
        await context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(HealthLog log, CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        context.HealthLogs.Update(log);
        await context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid logId, CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        await context.HealthLogs
            .Where(x => x.LogId == logId)
            .ExecuteDeleteAsync(ct);
    }
}
