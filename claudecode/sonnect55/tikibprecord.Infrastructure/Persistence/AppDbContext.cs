using Microsoft.EntityFrameworkCore;
using tikibprecord.Core.Domain.Entities;

namespace tikibprecord.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<BpRecord> BpRecords => Set<BpRecord>();

    public DbSet<GlucoseRecord> GlucoseRecords => Set<GlucoseRecord>();

    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // 모든 일시는 로컬 시각 TEXT 'yyyy-MM-dd HH:mm:ss' 로 저장한다
        configurationBuilder.Properties<DateTime>().HaveConversion<LocalDateTimeTextConverter>();
    }
}
