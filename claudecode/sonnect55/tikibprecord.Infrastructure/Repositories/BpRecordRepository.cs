using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Infrastructure.Persistence;

namespace tikibprecord.Infrastructure.Repositories;

public sealed class BpRecordRepository(IDbContextFactory<AppDbContext> dbFactory) : IBpRecordRepository
{
    public async Task<BpRecord?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.BpRecords.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<BpRecord>> GetListAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.BpRecords.AsNoTracking();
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

    public async Task<BpRecord?> GetLatestAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.BpRecords.AsNoTracking()
            .OrderByDescending(x => x.MeasuredAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<int> CountAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.BpRecords.CountAsync(ct);
    }

    public async Task<int> CountCreatedSinceAsync(DateTime since, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.BpRecords.CountAsync(x => x.CreatedAt > since, ct);
    }

    public async Task<BpRecord> AddAsync(BpRecord record, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        record.Id = 0;
        record.CreatedAt = default;
        record.UpdatedAt = default;
        db.BpRecords.Add(record);
        await db.SaveChangesAsync(ct);
        return record;
    }

    public async Task<bool> UpdateAsync(BpRecord record, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.BpRecords.FirstOrDefaultAsync(x => x.Id == record.Id, ct);
        if (entity is null)
        {
            return false;
        }

        entity.MeasuredAt = record.MeasuredAt;
        entity.Systolic = record.Systolic;
        entity.Diastolic = record.Diastolic;
        entity.Pulse = record.Pulse;
        entity.Arm = record.Arm;
        entity.TimeTag = record.TimeTag;
        entity.Memo = record.Memo;
        await db.SaveChangesAsync(ct);

        record.CreatedAt = entity.CreatedAt;
        record.UpdatedAt = entity.UpdatedAt;
        return true;
    }

    public async Task<BpRecord?> DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var entity = await db.BpRecords.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return null;
        }

        db.BpRecords.Remove(entity);
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task RestoreAsync(BpRecord record, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.BpRecords.Add(record);
        await db.SaveChangesAsync(ct);
    }
}
