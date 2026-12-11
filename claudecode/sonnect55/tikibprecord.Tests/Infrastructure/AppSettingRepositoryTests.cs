using tikibprecord.Core.Domain.Constants;
using tikibprecord.Infrastructure.Repositories;

namespace tikibprecord.Tests.Infrastructure;

public class AppSettingRepositoryTests
{
    [Fact]
    public async Task Set_NewKey_Inserts_ExistingKey_Updates()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new AppSettingRepository(db.Factory);

        await repo.SetAsync(SettingKeys.LastBackupAt, "2026-12-11 08:30:00");
        await repo.SetAsync(SettingKeys.FontScale, "LARGE");

        Assert.Equal("2026-12-11 08:30:00", await repo.GetAsync(SettingKeys.LastBackupAt));
        Assert.Equal("LARGE", await repo.GetAsync(SettingKeys.FontScale));
        Assert.Null(await repo.GetAsync("NO_SUCH_KEY"));
    }

    [Fact]
    public async Task Set_NullValue_IsStored()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new AppSettingRepository(db.Factory);

        await repo.SetAsync(SettingKeys.DefaultArm, "L");
        await repo.SetAsync(SettingKeys.DefaultArm, null);

        Assert.Null(await repo.GetAsync(SettingKeys.DefaultArm));
        Assert.True((await repo.GetAllAsync()).ContainsKey(SettingKeys.DefaultArm));
    }
}
