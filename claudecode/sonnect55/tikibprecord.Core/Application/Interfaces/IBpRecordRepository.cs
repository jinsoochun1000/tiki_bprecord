using tikibprecord.Core.Domain.Entities;

namespace tikibprecord.Core.Application.Interfaces;

public interface IBpRecordRepository
{
    Task<BpRecord?> GetByIdAsync(long id, CancellationToken ct = default);

    /// <summary>측정일시 최신순 목록. from/to 는 포함 범위이며 null 이면 제한 없음.</summary>
    Task<IReadOnlyList<BpRecord>> GetListAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default);

    /// <summary>가장 최근 측정 기록 (입력 화면 placeholder 용)</summary>
    Task<BpRecord?> GetLatestAsync(CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>지정 시각 이후에 생성된 기록 수 (백업 배너 용)</summary>
    Task<int> CountCreatedSinceAsync(DateTime since, CancellationToken ct = default);

    /// <summary>추가 후 발급된 Id 를 채운 엔터티를 돌려준다.</summary>
    Task<BpRecord> AddAsync(BpRecord record, CancellationToken ct = default);

    /// <summary>수정. 대상이 없으면 false.</summary>
    Task<bool> UpdateAsync(BpRecord record, CancellationToken ct = default);

    /// <summary>물리 삭제. 실행취소를 위해 삭제된 엔터티를 돌려주며 없으면 null.</summary>
    Task<BpRecord?> DeleteAsync(long id, CancellationToken ct = default);

    /// <summary>실행취소: 삭제된 엔터티를 같은 Id 로 다시 넣는다.</summary>
    Task RestoreAsync(BpRecord record, CancellationToken ct = default);
}
