using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Services;

namespace tikibprecord.Core.Application.UseCases;

public sealed class GlucoseUseCase(IGlucoseRecordRepository records) : IGlucoseUseCase
{
    public Task<GlucoseRecord?> GetLatestAsync(CancellationToken ct = default) => records.GetLatestAsync(ct);

    public Task<GlucoseRecord> SaveAsync(GlucoseEntryInput input, CancellationToken ct = default) =>
        records.AddAsync(ToEntity(0, input), ct);

    public async Task<bool> UndoSaveAsync(long id, CancellationToken ct = default) =>
        await records.DeleteAsync(id, ct) is not null;

    public Task<IReadOnlyList<GlucoseRecord>> ListAsync(DateTime? from, DateTime? to, CancellationToken ct = default) =>
        records.GetListAsync(from, to, ct);

    public Task<GlucoseRecord?> GetAsync(long id, CancellationToken ct = default) => records.GetByIdAsync(id, ct);

    public Task<bool> UpdateAsync(long id, GlucoseEntryInput input, CancellationToken ct = default) =>
        records.UpdateAsync(ToEntity(id, input), ct);

    public Task<GlucoseRecord?> DeleteAsync(long id, CancellationToken ct = default) => records.DeleteAsync(id, ct);

    public Task RestoreAsync(GlucoseRecord record, CancellationToken ct = default) => records.RestoreAsync(record, ct);

    private static GlucoseRecord ToEntity(long id, GlucoseEntryInput input)
    {
        if (!GlucoseRules.IsInRange(input.Glucose))
        {
            throw new ArgumentException("혈당 값이 유효 범위를 벗어났습니다.", nameof(input));
        }
        if (!Enum.IsDefined(input.Timing))
        {
            throw new ArgumentException("측정 시점이 올바르지 않습니다.", nameof(input));
        }

        return new GlucoseRecord
        {
            Id = id,
            MeasuredAt = input.MeasuredAt,
            Glucose = input.Glucose,
            Timing = input.Timing,
            Memo = TextNormalizer.Normalize(input.Memo),
        };
    }
}
