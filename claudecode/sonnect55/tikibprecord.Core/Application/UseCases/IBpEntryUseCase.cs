using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Application.UseCases;

/// <summary>혈압 입력 화면 유스케이스</summary>
public interface IBpEntryUseCase
{
    /// <summary>직전 기록(placeholder 용)과 기본 측정 팔</summary>
    Task<BpEntryDefaults> LoadDefaultsAsync(CancellationToken ct = default);

    /// <summary>검증 후 저장하고 혈압 단계를 판정한다. 값이 유효하지 않으면 <see cref="ArgumentException"/>.</summary>
    Task<BpSaveResult> SaveAsync(BpEntryInput input, CancellationToken ct = default);

    /// <summary>방금 저장한 기록을 취소(삭제)한다. 이미 없으면 false.</summary>
    Task<bool> UndoSaveAsync(long id, CancellationToken ct = default);
}

public sealed record BpEntryDefaults(BpRecord? Latest, MeasureArm? DefaultArm);

public sealed record BpEntryInput(
    DateTime MeasuredAt,
    int Systolic,
    int Diastolic,
    int? Pulse,
    MeasureArm? Arm,
    string? TimeTag,
    string? Memo);

public sealed record BpSaveResult(long Id, DateTime MeasuredAt, int Systolic, int Diastolic, int? Pulse, BpStage Stage);
