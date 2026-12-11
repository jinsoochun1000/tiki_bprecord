using Microsoft.EntityFrameworkCore;
using TikiBp.Domain.Entities;

namespace TikiBp.Infrastructure.Persistence;

public sealed class HealthDbContext(DbContextOptions<HealthDbContext> options) : DbContext(options)
{
    public DbSet<HealthLog> HealthLogs => Set<HealthLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<HealthLog>(entity =>
        {
            entity.ToTable("TB_HEALTH_LOG");

            entity.HasKey(e => e.LogId);

            entity.Property(e => e.LogId)
                .HasColumnName("LOG_ID")
                .ValueGeneratedNever();

            entity.Property(e => e.MeasureDt)
                .HasColumnName("MEASURE_DT")
                .IsRequired();

            entity.Property(e => e.Systolic)
                .HasColumnName("SYSTOLIC");

            entity.Property(e => e.Diastolic)
                .HasColumnName("DIASTOLIC");

            entity.Property(e => e.HeartRate)
                .HasColumnName("HEART_RATE");

            entity.Property(e => e.BloodSugar)
                .HasColumnName("BLOOD_SUGAR");

            entity.Property(e => e.MeasureTiming)
                .HasColumnName("MEASURE_TIMING")
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(e => e.Memo)
                .HasColumnName("MEMO")
                .HasMaxLength(500);

            entity.Property(e => e.CreatedDt)
                .HasColumnName("CREATED_DT")
                .IsRequired();

            entity.HasIndex(e => e.MeasureDt)
                .HasDatabaseName("IX_TB_HEALTH_LOG_MEASURE_DT");
        });
    }
}
