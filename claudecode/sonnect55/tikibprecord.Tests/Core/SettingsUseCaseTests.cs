using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Infrastructure.Repositories;
using tikibprecord.Tests.Infrastructure;

namespace tikibprecord.Tests.Core;

public class SettingsUseCaseTests
{
    [Fact]
    public async Task Get_Defaults()
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new SettingsUseCase(new AppSettingRepository(db.Factory));

        var prefs = await useCase.GetAsync();

        Assert.Contains(prefs.BackupRemindDays, SettingsUseCase.RemindDayOptions);
        Assert.Contains(prefs.BackupRemindCount, SettingsUseCase.RemindCountOptions);
        Assert.Equal(FontScale.Normal, prefs.FontScale);
        Assert.False(prefs.ScreenSecure);
    }

    [Fact]
    public async Task Set_All_RoundTrips()
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new SettingsUseCase(new AppSettingRepository(db.Factory));

        await useCase.SetBackupRemindDaysAsync(30);
        await useCase.SetBackupRemindCountAsync(100);
        await useCase.SetDefaultArmAsync(MeasureArm.Right);
        await useCase.SetFontScaleAsync(FontScale.ExtraLarge);
        await useCase.SetScreenSecureAsync(true);

        var prefs = await useCase.GetAsync();
        Assert.Equal(30, prefs.BackupRemindDays);
        Assert.Equal(100, prefs.BackupRemindCount);
        Assert.Equal(MeasureArm.Right, prefs.DefaultArm);
        Assert.Equal(FontScale.ExtraLarge, prefs.FontScale);
        Assert.True(prefs.ScreenSecure);

        await useCase.SetDefaultArmAsync(null);
        await useCase.SetScreenSecureAsync(false);
        prefs = await useCase.GetAsync();
        Assert.Null(prefs.DefaultArm);
        Assert.False(prefs.ScreenSecure);
    }

    [Fact]
    public async Task Set_InvalidOptions_Throw()
    {
        await using var db = await TestDatabase.CreateAsync();
        var useCase = new SettingsUseCase(new AppSettingRepository(db.Factory));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => useCase.SetBackupRemindDaysAsync(10));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => useCase.SetBackupRemindCountAsync(0));
    }

    [Fact]
    public async Task UnknownFontCode_FallsBackToNormal()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repo = new AppSettingRepository(db.Factory);
        await repo.SetAsync(SettingKeys.FontScale, "HUGE");

        var prefs = await new SettingsUseCase(repo).GetAsync();

        Assert.Equal(FontScale.Normal, prefs.FontScale);
    }

    [Theory]
    [InlineData(FontScale.Normal, "NORMAL")]
    [InlineData(FontScale.Large, "LARGE")]
    [InlineData(FontScale.ExtraLarge, "XLARGE")]
    public void FontCode_RoundTrips(FontScale scale, string code)
    {
        Assert.Equal(code, SettingsUseCase.ToCode(scale));
        Assert.Equal(scale, SettingsUseCase.ToFontScale(code));
    }
}
