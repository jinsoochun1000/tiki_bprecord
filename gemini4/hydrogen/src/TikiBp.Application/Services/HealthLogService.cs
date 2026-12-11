using TikiBp.Application.Interfaces;
using TikiBp.Application.Models;
using TikiBp.Domain.Entities;

namespace TikiBp.Application.Services;

public sealed class HealthLogService(IHealthLogRepository repository)
{
    public Task<IReadOnlyList<HealthLog>> GetRecentLogsAsync(int limit = 50, CancellationToken ct = default) =>
        repository.GetRecentLogsAsync(limit, ct);

    public Task<IReadOnlyList<HealthLog>> GetLogsForPeriodAsync(ChartPeriod period, CancellationToken ct = default)
    {
        var toDt = DateTime.Now;
        var fromDt = toDt.Date.AddDays(-(int)period);
        return repository.GetLogsByPeriodAsync(fromDt, toDt, ct);
    }

    public async Task<HealthLog> SaveQuickLogAsync(HealthLog log, CancellationToken ct = default)
    {
        if (!log.HasAnyMeasurement)
        {
            throw new ArgumentException("혈압, 심박수 또는 혈당 중 최소 한 가지 수치를 입력해주세요.");
        }

        ValidateRange(log.Systolic, 40, 300, "수축기 혈압");
        ValidateRange(log.Diastolic, 30, 200, "이완기 혈압");
        ValidateRange(log.HeartRate, 30, 250, "심박수");
        ValidateRange(log.BloodSugar, 20, 800, "혈당");

        if (log.LogId == Guid.Empty)
        {
            log.LogId = Guid.NewGuid();
        }

        log.CreatedDt = DateTime.Now;
        log.Memo = string.IsNullOrWhiteSpace(log.Memo) ? null : log.Memo.Trim();

        await repository.AddAsync(log, ct);
        return log;
    }

    public Task DeleteLogAsync(Guid logId, CancellationToken ct = default) =>
        repository.DeleteAsync(logId, ct);

    private static void ValidateRange(int? value, int min, int max, string fieldName)
    {
        if (value.HasValue && (value.Value < min || value.Value > max))
        {
            throw new ArgumentOutOfRangeException(fieldName, $"{fieldName} 수치는 {min}~{max} 범위여야 합니다.");
        }
    }
}
