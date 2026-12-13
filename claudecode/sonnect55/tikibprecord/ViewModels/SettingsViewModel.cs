using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Services;

namespace tikibprecord.ViewModels;

/// <summary>설정 화면 상태. 바꾸면 바로 저장하고 화면 설정은 즉시 적용한다.</summary>
public sealed class SettingsViewModel(ISettingsUseCase useCase, IDisplayService display)
{
    public static IReadOnlyList<int> RemindDayOptions => SettingsUseCase.RemindDayOptions;

    public static IReadOnlyList<int> RemindCountOptions => SettingsUseCase.RemindCountOptions;

    public AppPreferences? Prefs { get; private set; }

    public async Task LoadAsync() => Prefs = await useCase.GetAsync();

    public async Task SetRemindDaysAsync(int days)
    {
        await useCase.SetBackupRemindDaysAsync(days);
        await LoadAsync();
    }

    public async Task SetRemindCountAsync(int count)
    {
        await useCase.SetBackupRemindCountAsync(count);
        await LoadAsync();
    }

    public async Task SetDefaultArmAsync(MeasureArm? arm)
    {
        await useCase.SetDefaultArmAsync(arm);
        await LoadAsync();
    }

    public async Task SetFontScaleAsync(FontScale scale)
    {
        await useCase.SetFontScaleAsync(scale);
        display.ApplyFontScale(scale);
        await LoadAsync();
    }

    public async Task SetScreenSecureAsync(bool enabled)
    {
        await useCase.SetScreenSecureAsync(enabled);
        display.ApplyScreenSecure(enabled);
        await LoadAsync();
    }

    public static string FontScaleLabel(FontScale scale) => scale switch
    {
        FontScale.Large => "크게",
        FontScale.ExtraLarge => "아주 크게",
        _ => "보통",
    };
}
