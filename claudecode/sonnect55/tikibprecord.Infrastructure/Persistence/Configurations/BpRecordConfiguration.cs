using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;
using static tikibprecord.Core.Domain.Constants.MeasurementLimits;

namespace tikibprecord.Infrastructure.Persistence.Configurations;

public class BpRecordConfiguration : IEntityTypeConfiguration<BpRecord>
{
    public void Configure(EntityTypeBuilder<BpRecord> builder)
    {
        builder.ToTable("TB_BP_RECORD", t =>
        {
            t.HasCheckConstraint("CK_TB_BP_RECORD_MEASURED_AT", SqlFragments.ValidDateTime("MEASURED_AT"));
            t.HasCheckConstraint("CK_TB_BP_RECORD_SYSTOLIC", $"SYSTOLIC BETWEEN {SystolicMin} AND {SystolicMax}");
            t.HasCheckConstraint("CK_TB_BP_RECORD_DIASTOLIC", $"DIASTOLIC BETWEEN {DiastolicMin} AND {DiastolicMax}");
            t.HasCheckConstraint("CK_TB_BP_RECORD_PULSE", $"PULSE BETWEEN {PulseMin} AND {PulseMax}");
            t.HasCheckConstraint("CK_TB_BP_RECORD_ARM", "ARM IN ('L','R')");
            t.HasCheckConstraint("CK_TB_BP_RECORD_SYS_GT_DIA", "SYSTOLIC > DIASTOLIC");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("ID").ValueGeneratedOnAdd();
        builder.Property(x => x.MeasuredAt).HasColumnName("MEASURED_AT").IsRequired();
        builder.Property(x => x.Systolic).HasColumnName("SYSTOLIC").IsRequired();
        builder.Property(x => x.Diastolic).HasColumnName("DIASTOLIC").IsRequired();
        builder.Property(x => x.Pulse).HasColumnName("PULSE");
        builder.Property(x => x.Arm).HasColumnName("ARM")
            .HasConversion(new ValueConverter<MeasureArm, string>(v => v.ToCode(), v => CodeValues.ToMeasureArm(v)));
        builder.Property(x => x.TimeTag).HasColumnName("TIME_TAG");
        builder.Property(x => x.Memo).HasColumnName("MEMO");
        builder.Property(x => x.CreatedAt).HasColumnName("CREATED_AT").IsRequired().HasDefaultValueSql(SqlFragments.LocalNow);
        builder.Property(x => x.UpdatedAt).HasColumnName("UPDATED_AT").IsRequired().HasDefaultValueSql(SqlFragments.LocalNow);

        builder.HasIndex(x => x.MeasuredAt)
            .IsDescending()
            .HasDatabaseName("IX_TB_BP_RECORD_MEASURED_AT");
    }
}
