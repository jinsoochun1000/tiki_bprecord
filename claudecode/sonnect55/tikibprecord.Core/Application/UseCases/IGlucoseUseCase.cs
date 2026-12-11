using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Application.UseCases;

public sealed record GlucoseEntryInput(DateTime MeasuredAt, int Glucose, GlucoseTiming Timing, string? Memo);

/// <summary>혈당 기록 입력·목록·수정·삭제</summary>
public interface IGlucoseUseCase
{
    Task<GlucoseRecord?> GetLatestAsync(CancellationToken ct = default);

    /// <summary>검증 후 저장. 범위 밖이면 <see cref="ArgumentException"/>.</summary>
    Task<GlucoseRecord> SaveAsync(GlucoseEntryInput input, CancellationToken ct = default);

    /// <summary>방금 저장한 기록 취소 (삭제)</summary>
    Task<bool> UndoSaveAsync(long id, CancellationToken ct = default);

    /// <summary>기간 안의 기록, 최신순</summary>
    Task<IReadOnlyList<GlucoseRecord>> ListAsync(DateTime? from, DateTime? to, CancellationToken ct = default);

    Task<GlucoseRecord?> GetAsync(long id, CancellationToken ct = default);

    Task<bool> UpdateAsync(long id, GlucoseEntryInput input, CancellationToken ct = default);

    Task<GlucoseRecord?> DeleteAsync(long id, CancellationToken ct = default);

    Task RestoreAsync(GlucoseRecord record, CancellationToken ct = default);
}
