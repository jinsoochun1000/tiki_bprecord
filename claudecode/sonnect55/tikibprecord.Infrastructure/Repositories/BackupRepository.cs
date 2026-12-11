using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Application.Backup;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Infrastructure.Persistence;

namespace tikibprecord.Infrastructure.Repositories;

public sealed class BackupRepository(IDbContextFactory<AppDbContext> dbFactory) : IBackupRepository
{
    public async Task<IReadOnlyList<BpRecord>> GetAllBpAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.BpRecords.AsNoTracking().OrderBy(x => x.MeasuredAt).ThenBy(x => x.Id).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<GlucoseRecord>> GetAllGlucoseAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.GlucoseRecords.AsNoTracking().OrderBy(x => x.MeasuredAt).ThenBy(x => x.Id).ToListAsync(ct);
    }

    public async Task<DateTime?> GetEarliestCreatedAtAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var bp = await db.BpRecords.OrderBy(x => x.CreatedAt).Select(x => (DateTime?)x.CreatedAt).FirstOrDefaultAsync(ct);
        var glucose = await db.GlucoseRecords.OrderBy(x => x.CreatedAt).Select(x => (DateTime?)x.CreatedAt).FirstOrDefaultAsync(ct);
        return (bp, glucose) switch
        {
            ({ } a, { } b) => a < b ? a : b,
            ({ } a, null) => a,
            (null, { } b) => b,
            _ => null,
        };
    }

    public async Task<ImportResult> ImportAsync(
        IReadOnlyList<BpRecord> bp,
        IReadOnlyList<GlucoseRecord> glucose,
        IReadOnlyDictionary<string, string?>? settings,
        ImportMode mode,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        HashSet<(DateTime, int, int, int?)> bpKeys;
        HashSet<(DateTime, int, string)> glucoseKeys;
        if (mode == ImportMode.Replace)
        {
            await db.BpRecords.ExecuteDeleteAsync(ct);
            await db.GlucoseRecords.ExecuteDeleteAsync(ct);
            bpKeys = [];
            glucoseKeys = [];
        }
        else
        {
            bpKeys = (await db.BpRecords.AsNoTracking()
                    .Select(x => new { x.MeasuredAt, x.Systolic, x.Diastolic, x.Pulse }).ToListAsync(ct))
                .Select(x => (x.MeasuredAt, x.Systolic, x.Diastolic, x.Pulse)).ToHashSet();
            glucoseKeys = (await db.GlucoseRecords.AsNoTracking()
                    .Select(x => new { x.MeasuredAt, x.Glucose, x.Timing }).ToListAsync(ct))
                .Select(x => (x.MeasuredAt, x.Glucose, x.Timing.ToString())).ToHashSet();
        }

        int added = 0, skipped = 0;
        foreach (var r in bp)
        {
            // 파일 안에서 겹치는 기록도 한 번만 넣는다
            if (!bpKeys.Add((r.MeasuredAt, r.Systolic, r.Diastolic, r.Pulse)))
            {
                skipped++;
                continue;
            }
            r.Id = 0;
            db.BpRecords.Add(r);
            added++;
        }
        foreach (var r in glucose)
        {
            if (!glucoseKeys.Add((r.MeasuredAt, r.Glucose, r.Timing.ToString())))
            {
                skipped++;
                continue;
            }
            r.Id = 0;
            db.GlucoseRecords.Add(r);
            added++;
        }

        if (settings is not null)
        {
            var existing = await db.AppSettings.ToDictionaryAsync(x => x.Key, ct);
            foreach (var (key, value) in settings)
            {
                if (existing.TryGetValue(key, out var entity))
                {
                    entity.Value = value;
                }
                else
                {
                    db.AppSettings.Add(new AppSetting { Key = key, Value = value });
                }
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new ImportResult(added, skipped);
    }
}
