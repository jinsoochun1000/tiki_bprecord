using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Services;

namespace tikibprecord.Core.Application.UseCases;

public sealed class BpRecordUseCase(IBpRecordRepository records) : IBpRecordUseCase
{
    public async Task<IReadOnlyList<BpRecordView>> ListAsync(DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var list = await records.GetListAsync(from, to, ct);
        return list.Select(r => new BpRecordView(r, BpClassifier.Classify(r.Systolic, r.Diastolic))).ToList();
    }

    public Task<BpRecord?> GetAsync(long id, CancellationToken ct = default) => records.GetByIdAsync(id, ct);

    public Task<bool> UpdateAsync(long id, BpEntryInput input, CancellationToken ct = default)
    {
        if (!BpValueRules.IsValid(input.Systolic, input.Diastolic, input.Pulse))
        {
            throw new ArgumentException("혈압 값이 유효 범위를 벗어났습니다.", nameof(input));
        }

        return records.UpdateAsync(new BpRecord
        {
            Id = id,
            MeasuredAt = input.MeasuredAt,
            Systolic = input.Systolic,
            Diastolic = input.Diastolic,
            Pulse = input.Pulse,
            Arm = input.Arm,
            TimeTag = TextNormalizer.Normalize(input.TimeTag),
            Memo = TextNormalizer.Normalize(input.Memo),
        }, ct);
    }

    public Task<BpRecord?> DeleteAsync(long id, CancellationToken ct = default) => records.DeleteAsync(id, ct);

    public Task RestoreAsync(BpRecord record, CancellationToken ct = default) => records.RestoreAsync(record, ct);
}
