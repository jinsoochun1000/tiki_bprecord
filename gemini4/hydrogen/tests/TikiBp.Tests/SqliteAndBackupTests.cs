using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TikiBp.Application.Interfaces;
using TikiBp.Application.Services;
using TikiBp.Domain.Entities;
using TikiBp.Domain.Enums;
using TikiBp.Infrastructure;
using TikiBp.Infrastructure.Persistence;

namespace TikiBp.Tests;

public sealed class SqliteAndBackupTests : IDisposable
{
    private readonly string _dbPath;
    private readonly ServiceProvider _provider;

    public SqliteAndBackupTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"tikibp_test_{Guid.NewGuid():N}.db3");
        var services = new ServiceCollection();
        services.AddInfrastructure(_dbPath);
        _provider = services.BuildServiceProvider();
    }

    [Fact]
    public async Task DatabaseInitializer_EnablesWalModeAndCreatesTbHealthLog()
    {
        var initializer = _provider.GetRequiredService<DatabaseInitializer>();
        await initializer.InitializeAsync();

        var factory = _provider.GetRequiredService<IDbContextFactory<HealthDbContext>>();
        await using var context = await factory.CreateDbContextAsync();

        var connection = context.Database.GetDbConnection();
        await connection.OpenAsync();

        await using var walCmd = connection.CreateCommand();
        walCmd.CommandText = "PRAGMA journal_mode;";
        var journalMode = (await walCmd.ExecuteScalarAsync())?.ToString();
        Assert.Equal("wal", journalMode, ignoreCase: true);

        await using var tableCmd = connection.CreateCommand();
        tableCmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='TB_HEALTH_LOG';";
        var tableName = (await tableCmd.ExecuteScalarAsync())?.ToString();
        Assert.Equal("TB_HEALTH_LOG", tableName);
    }

    [Fact]
    public async Task BackupService_ExportsCsvAndJson_AndImportsWithMergeAndOverwrite()
    {
        var initializer = _provider.GetRequiredService<DatabaseInitializer>();
        await initializer.InitializeAsync();

        var logService = _provider.GetRequiredService<HealthLogService>();
        var backupService = _provider.GetRequiredService<IBackupService>();

        var first = await logService.SaveQuickLogAsync(new HealthLog
        {
            MeasureDt = new DateTime(2026, 12, 10, 7, 30, 0),
            Systolic = 118,
            Diastolic = 76,
            HeartRate = 68,
            BloodSugar = 94,
            MeasureTiming = MeasureTiming.UponWaking,
            Memo = "약 복용, 컨디션 양호"
        });

        var jsonBackup = await backupService.ExportToJsonAsync();
        var csvBackup = await backupService.ExportToCsvAsync();

        Assert.StartsWith("\uFEFF", csvBackup);
        Assert.Contains("측정일시,시점,수축기(mmHg)", csvBackup);
        Assert.Contains("\"약 복용, 컨디션 양호\"", csvBackup);

        // Add a second record after backup
        await logService.SaveQuickLogAsync(new HealthLog
        {
            MeasureDt = new DateTime(2026, 12, 11, 8, 0, 0),
            Systolic = 145,
            Diastolic = 92,
            HeartRate = 80,
            MeasureTiming = MeasureTiming.Fasting
        });

        // Merge should skip `first.LogId` (already exists) and keep both records
        var mergeResult = await backupService.ImportFromJsonAsync(jsonBackup, ImportMode.MergeSkipDuplicates);
        Assert.Equal(1, mergeResult.TotalInFile);
        Assert.Equal(0, mergeResult.ImportedCount);
        Assert.Equal(1, mergeResult.SkippedCount);

        var allAfterMerge = await logService.GetRecentLogsAsync(10);
        Assert.Equal(2, allAfterMerge.Count);

        // Overwrite should restore exact snapshot (1 record)
        var overwriteResult = await backupService.ImportFromJsonAsync(jsonBackup, ImportMode.Overwrite);
        Assert.Equal(1, overwriteResult.ImportedCount);

        var allAfterOverwrite = await logService.GetRecentLogsAsync(10);
        Assert.Single(allAfterOverwrite);
        Assert.Equal(first.LogId, allAfterOverwrite[0].LogId);
    }

    public void Dispose()
    {
        _provider.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            var path = _dbPath + suffix;
            if (File.Exists(path))
            {
                try { File.Delete(path); } catch { /* ignore cleanup lock */ }
            }
        }
    }
}
