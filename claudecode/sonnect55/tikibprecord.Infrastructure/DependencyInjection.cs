using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Infrastructure.Persistence;
using tikibprecord.Infrastructure.Repositories;

namespace tikibprecord.Infrastructure;

public static class DependencyInjection
{
    /// <summary>DbContextFactory, Repository, DB 초기화기를 등록한다.</summary>
    /// <param name="databasePath">SQLite 파일 전체 경로 (앱 전용 저장소)</param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string databasePath)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddDbContextFactory<AppDbContext>((sp, options) => options
            .UseSqlite($"Data Source={databasePath}")
            .AddInterceptors(new AuditSaveChangesInterceptor(sp.GetRequiredService<TimeProvider>())));

        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();
        services.AddScoped<IBpRecordRepository, BpRecordRepository>();
        services.AddScoped<IGlucoseRecordRepository, GlucoseRecordRepository>();
        services.AddScoped<IAppSettingRepository, AppSettingRepository>();
        services.AddScoped<IBackupRepository, BackupRepository>();

        return services;
    }
}
