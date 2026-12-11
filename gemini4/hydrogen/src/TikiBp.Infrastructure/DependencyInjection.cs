using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TikiBp.Application.Interfaces;
using TikiBp.Application.Services;
using TikiBp.Infrastructure.Persistence;
using TikiBp.Infrastructure.Repositories;
using TikiBp.Infrastructure.Services;

namespace TikiBp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string dbPath)
    {
        var directory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var connectionString = $"Data Source={dbPath};Cache=Shared";

        services.AddDbContextFactory<HealthDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddSingleton<DatabaseInitializer>();
        services.AddScoped<IHealthLogRepository, SqliteHealthLogRepository>();
        services.AddScoped<IBackupService, BackupService>();
        services.AddScoped<HealthLogService>();

        return services;
    }
}
