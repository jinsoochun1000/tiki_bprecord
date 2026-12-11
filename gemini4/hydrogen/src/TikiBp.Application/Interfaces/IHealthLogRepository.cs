using TikiBp.Domain.Entities;

namespace TikiBp.Application.Interfaces;

public interface IHealthLogRepository
{
    Task<IReadOnlyList<HealthLog>> GetRecentLogsAsync(int limit = 50, CancellationToken ct = default);
    Task<IReadOnlyList<HealthLog>> GetLogsByPeriodAsync(DateTime fromDt, DateTime toDt, CancellationToken ct = default);
    Task<HealthLog?> GetByIdAsync(Guid logId, CancellationToken ct = default);
    Task AddAsync(HealthLog log, CancellationToken ct = default);
    Task UpdateAsync(HealthLog log, CancellationToken ct = default);
    Task DeleteAsync(Guid logId, CancellationToken ct = default);
}
