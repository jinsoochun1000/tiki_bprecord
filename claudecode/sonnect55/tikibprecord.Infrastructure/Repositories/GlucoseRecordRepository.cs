using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Infrastructure.Persistence;

namespace tikibprecord.Infrastructure.Repositories;

public sealed class GlucoseRecordRepository(IDbContextFactory<AppDbContext> dbFactory) : IGlucoseRecordRepository
{
    public async Task<GlucoseRecord?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.GlucoseRecords.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<GlucoseRecord>> GetListAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.GlucoseRecords.AsNoTracking();
        if (from is { } f)
        {
            query = query.Where(x => x.MeasuredAt >= f);
        }
        if (to is { } t)
        {
            query = query.Where(x => x.MeasuredAt <= t);
        }
        return await query
            .OrderByDescending(x => x.MeasuredAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync(ct);
    }

    public async Task<GlucoseRecord?> GetLatestAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.GlucoseRecords.AsNoTracking()
            .OrderByDescending(x => x.MeasuredAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<int> CountAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.GlucoseRecords.CountAsync(ct);
    }

    public async Task<int> CountCreatedSinceAsync(DateTime since, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.GlucoseRecords.CountAsync(x => x.CreatedAt > since, ct);
    }

    public async Task<GlucoseRecord> AddAsync(GlucoseRecord record, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        record.Id = 0;
        record.CreatedAt = default;
        record.UpdatedAt = default;
        db.GlucoseRecords.Add(record);
        await db.SaveChangesAsync(ct);
        return record;
    }

    public async Task<bool> UpdateAsync(GlucoseRecord record, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.GlucoseRecords.FirstOrDefaultAsync(x => x.Id == record.Id, ct);
        if (entity is null)
        {
            return false;
        }

        entity.MeasuredAt = record.MeasuredAt;
        entity.Glucose = record.Glucose;
        entity.Timing = record.Timing;
        entity.Memo = record.Memo;
        await db.SaveChangesAsync(ct);

        record.CreatedAt = entity.CreatedAt;
        record.UpdatedAt = entity.UpdatedAt;
        return true;
    }

    public async Task<GlucoseRecord?> DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.GlucoseRecords.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return null;
        }

        db.GlucoseRecords.Remove(entity);
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task RestoreAsync(GlucoseRecord record, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.GlucoseRecords.Add(record);
        await db.SaveChangesAsync(ct);
    }
}
