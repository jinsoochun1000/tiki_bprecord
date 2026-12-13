using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Application.UseCases;

/// <summary>혈압 기록 목록·수정·삭제 유스케이스</summary>
public interface IBpRecordUseCase
{
    Task<IReadOnlyList<BpRecordView>> ListAsync(DateTime? from, DateTime? to, CancellationToken ct = default);

    Task<BpRecord?> GetAsync(long id, CancellationToken ct = default);

    /// <summary>값을 검증한 뒤 수정한다. 값이 유효하지 않으면 <see cref="ArgumentException"/>, 대상이 없으면 false.</summary>
    Task<bool> UpdateAsync(long id, BpEntryInput input, CancellationToken ct = default);

    /// <summary>물리 삭제. 실행취소용으로 삭제된 기록을 돌려준다.</summary>
    Task<BpRecord?> DeleteAsync(long id, CancellationToken ct = default);

    /// <summary>삭제 실행취소</summary>
    Task RestoreAsync(BpRecord record, CancellationToken ct = default);
}

public sealed record BpRecordView(BpRecord Record, BpStage Stage);
