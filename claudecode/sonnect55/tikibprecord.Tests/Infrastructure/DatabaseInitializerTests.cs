using tikibprecord.Core.Domain.Constants;
using tikibprecord.Infrastructure.Persistence;
using tikibprecord.Infrastructure.Repositories;

namespace tikibprecord.Tests.Infrastructure;

public class DatabaseInitializerTests
{
    [Fact]
    public async Task Initialize_CreatesTablesAndSeedsDefaultSettings()
    {
        await using var db = await TestDatabase.CreateAsync();

        Assert.Equal(1L, await db.ScalarAsync("SELECT count(*) FROM sqlite_master WHERE name = 'TB_BP_RECORD'"));
        Assert.Equal(1L, await db.ScalarAsync("SELECT count(*) FROM sqlite_master WHERE name = 'TB_GLUCOSE_RECORD'"));
        Assert.Equal(1L, await db.ScalarAsync("SELECT count(*) FROM sqlite_master WHERE name = 'IX_TB_BP_RECORD_MEASURED_AT'"));

        var settings = await new AppSettingRepository(db.Factory).GetAllAsync();
        Assert.Equal(SettingKeys.Defaults.Count, settings.Count);
        Assert.Equal("14", settings[SettingKeys.BackupRemindDays]);
        Assert.Equal("50", settings[SettingKeys.BackupRemindCount]);
        Assert.False(settings.ContainsKey(SettingKeys.LastBackupAt));
    }

    [Fact]
    public async Task Initialize_RunTwice_KeepsDataAndUserSettings()
    {
        await using var db = await TestDatabase.CreateAsync();
        var settings = new AppSettingRepository(db.Factory);
        await settings.SetAsync(SettingKeys.BackupRemindDays, "7");

        await new DatabaseInitializer(db.Factory).InitializeAsync();

        Assert.Equal("7", await settings.GetAsync(SettingKeys.BackupRemindDays));
    }
}
