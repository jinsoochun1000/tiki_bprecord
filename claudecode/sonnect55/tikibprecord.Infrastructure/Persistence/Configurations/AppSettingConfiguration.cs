using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Entities;

namespace tikibprecord.Infrastructure.Persistence.Configurations;

public class AppSettingConfiguration : IEntityTypeConfiguration<AppSetting>
{
    public void Configure(EntityTypeBuilder<AppSetting> builder)
    {
        builder.ToTable("TB_APP_SETTING");

        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).HasColumnName("SETTING_KEY");
        builder.Property(x => x.Value).HasColumnName("SETTING_VALUE");

        builder.HasData(SettingKeys.Defaults.Select(kv => new AppSetting { Key = kv.Key, Value = kv.Value }));
    }
}
