using tikibprecord.Core.Domain.Entities;

namespace tikibprecord.Core.Application.Interfaces;

public interface IGlucoseRecordRepository
{
    Task<GlucoseRecord?> GetByIdAsync(long id, CancellationToken ct = default);

    Task<IReadOnlyList<GlucoseRecord>> GetListAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default);

    Task<GlucoseRecord?> GetLatestAsync(CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountCreatedSinceAsync(DateTime since, CancellationToken ct = default);

    Task<GlucoseRecord> AddAsync(GlucoseRecord record, CancellationToken ct = default);

    Task<bool> UpdateAsync(GlucoseRecord record, CancellationToken ct = default);

    Task<GlucoseRecord?> DeleteAsync(long id, CancellationToken ct = default);

    Task RestoreAsync(GlucoseRecord record, CancellationToken ct = default);
}
