using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Entities;
using static tikibprecord.Core.Domain.Constants.MeasurementLimits;

namespace tikibprecord.Infrastructure.Persistence.Configurations;

public class GlucoseRecordConfiguration : IEntityTypeConfiguration<GlucoseRecord>
{
    public void Configure(EntityTypeBuilder<GlucoseRecord> builder)
    {
        var timingCodes = string.Join(",", CodeValues.GlucoseTimingCodes.Select(c => $"'{c}'"));

        builder.ToTable("TB_GLUCOSE_RECORD", t =>
        {
            t.HasCheckConstraint("CK_TB_GLUCOSE_RECORD_MEASURED_AT", SqlFragments.ValidDateTime("MEASURED_AT"));
            t.HasCheckConstraint("CK_TB_GLUCOSE_RECORD_GLUCOSE", $"GLUCOSE BETWEEN {GlucoseMin} AND {GlucoseMax}");
            t.HasCheckConstraint("CK_TB_GLUCOSE_RECORD_TIMING", $"TIMING IN ({timingCodes})");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("ID").ValueGeneratedOnAdd();
        builder.Property(x => x.MeasuredAt).HasColumnName("MEASURED_AT").IsRequired();
        builder.Property(x => x.Glucose).HasColumnName("GLUCOSE").IsRequired();
        builder.Property(x => x.Timing).HasColumnName("TIMING").IsRequired()
            .HasConversion(v => v.ToCode(), v => CodeValues.ToGlucoseTiming(v));
        builder.Property(x => x.Memo).HasColumnName("MEMO");
        builder.Property(x => x.CreatedAt).HasColumnName("CREATED_AT").IsRequired().HasDefaultValueSql(SqlFragments.LocalNow);
        builder.Property(x => x.UpdatedAt).HasColumnName("UPDATED_AT").IsRequired().HasDefaultValueSql(SqlFragments.LocalNow);

        builder.HasIndex(x => x.MeasuredAt)
            .IsDescending()
            .HasDatabaseName("IX_TB_GLUCOSE_RECORD_MEASURED_AT");
    }
}
