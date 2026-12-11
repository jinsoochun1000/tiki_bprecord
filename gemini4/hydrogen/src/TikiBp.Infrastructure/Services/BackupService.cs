using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TikiBp.Application.Interfaces;
using TikiBp.Domain.Entities;
using TikiBp.Domain.Enums;
using TikiBp.Domain.Services;
using TikiBp.Infrastructure.Persistence;

namespace TikiBp.Infrastructure.Services;

public sealed class BackupService(IDbContextFactory<HealthDbContext> contextFactory) : IBackupService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record BackupEnvelope(
        string AppName,
        int SchemaVersion,
        DateTime ExportedAt,
        List<HealthLog> Logs);

    public async Task<string> ExportToJsonAsync(CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        var logs = await context.HealthLogs
            .AsNoTracking()
            .OrderByDescending(x => x.MeasureDt)
            .ToListAsync(ct);

        var envelope = new BackupEnvelope(
            AppName: "TikiBp",
            SchemaVersion: 1,
            ExportedAt: DateTime.Now,
            Logs: logs);

        return JsonSerializer.Serialize(envelope, JsonOptions);
    }

    public async Task<string> ExportToCsvAsync(CancellationToken ct = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(ct);
        var logs = await context.HealthLogs
            .AsNoTracking()
            .OrderByDescending(x => x.MeasureDt)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        // UTF-8 BOM for Excel Korean compatibility
        sb.Append('\uFEFF');
        sb.AppendLine("측정일시,시점,수축기(mmHg),이완기(mmHg),심박수(bpm),혈당(mg/dL),상태,메모,등록일시,기록ID");

        foreach (var log in logs)
        {
            var eval = HealthStatusEvaluator.EvaluateOverall(log);
            var fields = new[]
            {
                log.MeasureDt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                log.MeasureTiming.ToKoreanLabel(),
                log.Systolic?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                log.Diastolic?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                log.HeartRate?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                log.BloodSugar?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                eval.Label,
                log.Memo ?? string.Empty,
                log.CreatedDt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                log.LogId.ToString("D")
            };

            sb.AppendLine(string.Join(",", fields.Select(EscapeCsv)));
        }

        return sb.ToString();
    }

    public async Task<BackupImportResult> ImportFromJsonAsync(
        string jsonContent,
        ImportMode mode,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(jsonContent))
        {
            throw new ArgumentException("백업 파일 내용이 비어 있습니다.");
        }

        var logs = ParseBackupLogs(jsonContent);
        if (logs.Count == 0)
        {
            return new BackupImportResult(0, 0, 0);
        }

        await using var context = await contextFactory.CreateDbContextAsync(ct);
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        int imported = 0;
        int skipped = 0;

        if (mode == ImportMode.Overwrite)
        {
            await context.HealthLogs.ExecuteDeleteAsync(ct);
            foreach (var log in logs)
            {
                if (log.LogId == Guid.Empty)
                {
                    log.LogId = Guid.NewGuid();
                }

                context.HealthLogs.Add(log);
                imported++;
            }
        }
        else
        {
            var existingIds = (await context.HealthLogs
                .AsNoTracking()
                .Select(x => x.LogId)
                .ToListAsync(ct))
                .ToHashSet();

            foreach (var log in logs)
            {
                if (log.LogId != Guid.Empty && existingIds.Contains(log.LogId))
                {
                    skipped++;
                    continue;
                }

                if (log.LogId == Guid.Empty)
                {
                    log.LogId = Guid.NewGuid();
                }

                existingIds.Add(log.LogId);
                context.HealthLogs.Add(log);
                imported++;
            }
        }

        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new BackupImportResult(logs.Count, imported, skipped);
    }

    private static List<HealthLog> ParseBackupLogs(string jsonContent)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonContent);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<HealthLog>>(jsonContent, JsonOptions) ?? [];
            }

            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                var envelope = JsonSerializer.Deserialize<BackupEnvelope>(jsonContent, JsonOptions);
                if (envelope?.Logs is not null)
                {
                    return envelope.Logs;
                }
            }
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("올바른 JSON 백업 파일 형식이 아닙니다.", ex);
        }

        throw new InvalidOperationException("지원하지 않는 백업 파일 구조입니다.");
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
