using tikibprecord.Core.Application.Backup;
using tikibprecord.Core.Domain.Entities;

namespace tikibprecord.Core.Application.Interfaces;

public interface IBackupRepository
{
    Task<IReadOnlyList<BpRecord>> GetAllBpAsync(CancellationToken ct = default);

    Task<IReadOnlyList<GlucoseRecord>> GetAllGlucoseAsync(CancellationToken ct = default);

    /// <summary>혈압·혈당 기록 중 가장 이른 생성 시각 (기록이 없으면 null)</summary>
    Task<DateTime?> GetEarliestCreatedAtAsync(CancellationToken ct = default);

    /// <summary>
    /// 단일 트랜잭션으로 가져온다. 병합이면 같은 측정일시·값의 기록은 건너뛰고,
    /// 전체 교체면 기존 기록을 지운 뒤 넣는다. settings 가 있으면 해당 키를 덮어쓴다.
    /// </summary>
    Task<ImportResult> ImportAsync(
        IReadOnlyList<BpRecord> bp,
        IReadOnlyList<GlucoseRecord> glucose,
        IReadOnlyDictionary<string, string?>? settings,
        ImportMode mode,
        CancellationToken ct = default);
}
