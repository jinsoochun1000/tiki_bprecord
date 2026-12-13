using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Services;

namespace tikibprecord.Core.Application.UseCases;

public sealed class BpEntryUseCase(IBpRecordRepository records, IAppSettingRepository settings) : IBpEntryUseCase
{
    public async Task<BpEntryDefaults> LoadDefaultsAsync(CancellationToken ct = default)
    {
        var latest = await records.GetLatestAsync(ct);
        var armCode = await settings.GetAsync(SettingKeys.DefaultArm, ct);
        var defaultArm = armCode is "L" or "R" ? CodeValues.ToMeasureArm(armCode) : (Domain.Enums.MeasureArm?)null;
        return new BpEntryDefaults(latest, defaultArm);
    }

    public async Task<BpSaveResult> SaveAsync(BpEntryInput input, CancellationToken ct = default)
    {
        if (!BpValueRules.IsValid(input.Systolic, input.Diastolic, input.Pulse))
        {
            throw new ArgumentException("혈압 값이 유효 범위를 벗어났습니다.", nameof(input));
        }

        var saved = await records.AddAsync(new BpRecord
        {
            MeasuredAt = input.MeasuredAt,
            Systolic = input.Systolic,
            Diastolic = input.Diastolic,
            Pulse = input.Pulse,
            Arm = input.Arm,
            TimeTag = TextNormalizer.Normalize(input.TimeTag),
            Memo = TextNormalizer.Normalize(input.Memo),
        }, ct);

        return new BpSaveResult(
            saved.Id,
            saved.MeasuredAt,
            saved.Systolic,
            saved.Diastolic,
            saved.Pulse,
            BpClassifier.Classify(saved.Systolic, saved.Diastolic));
    }

    public async Task<bool> UndoSaveAsync(long id, CancellationToken ct = default) =>
        await records.DeleteAsync(id, ct) is not null;
}
