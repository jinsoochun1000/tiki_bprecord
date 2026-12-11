using System.Globalization;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Application.UseCases;

public sealed class SettingsUseCase(IAppSettingRepository settings) : ISettingsUseCase
{
    public static IReadOnlyList<int> RemindDayOptions { get; } = [7, 14, 30];

    public static IReadOnlyList<int> RemindCountOptions { get; } = [30, 50, 100];

    public const int DefaultRemindDays = 14;
    public const int DefaultRemindCount = 50;

    public async Task<AppPreferences> GetAsync(CancellationToken ct = default)
    {
        var all = await settings.GetAllAsync(ct);
        return new AppPreferences(
            ReadInt(all, SettingKeys.BackupRemindDays, DefaultRemindDays),
            ReadInt(all, SettingKeys.BackupRemindCount, DefaultRemindCount),
            all.GetValueOrDefault(SettingKeys.DefaultArm) is "L" or "R" ? CodeValues.ToMeasureArm(all[SettingKeys.DefaultArm]!) : null,
            ToFontScale(all.GetValueOrDefault(SettingKeys.FontScale)),
            all.GetValueOrDefault(SettingKeys.ScreenSecure) == "Y",
            DateTime.TryParseExact(all.GetValueOrDefault(SettingKeys.LastBackupAt), CodeValues.DateTimeFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var at) ? at : null);
    }

    public Task SetBackupRemindDaysAsync(int days, CancellationToken ct = default)
    {
        if (!RemindDayOptions.Contains(days))
        {
            throw new ArgumentOutOfRangeException(nameof(days));
        }
        return settings.SetAsync(SettingKeys.BackupRemindDays, days.ToString(CultureInfo.InvariantCulture), ct);
    }

    public Task SetBackupRemindCountAsync(int count, CancellationToken ct = default)
    {
        if (!RemindCountOptions.Contains(count))
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        return settings.SetAsync(SettingKeys.BackupRemindCount, count.ToString(CultureInfo.InvariantCulture), ct);
    }

    public Task SetDefaultArmAsync(MeasureArm? arm, CancellationToken ct = default) =>
        settings.SetAsync(SettingKeys.DefaultArm, arm?.ToCode(), ct);

    public Task SetFontScaleAsync(FontScale scale, CancellationToken ct = default) =>
        settings.SetAsync(SettingKeys.FontScale, ToCode(scale), ct);

    public Task SetScreenSecureAsync(bool enabled, CancellationToken ct = default) =>
        settings.SetAsync(SettingKeys.ScreenSecure, enabled ? "Y" : "N", ct);

    public static string ToCode(FontScale scale) => scale switch
    {
        FontScale.Normal => "NORMAL",
        FontScale.Large => "LARGE",
        FontScale.ExtraLarge => "XLARGE",
        _ => throw new ArgumentOutOfRangeException(nameof(scale)),
    };

    /// <summary>모르는 값은 보통으로 본다 (손상된 설정 때문에 앱이 멈추지 않게).</summary>
    public static FontScale ToFontScale(string? code) => code switch
    {
        "LARGE" => FontScale.Large,
        "XLARGE" => FontScale.ExtraLarge,
        _ => FontScale.Normal,
    };

    private static int ReadInt(IReadOnlyDictionary<string, string?> all, string key, int fallback) =>
        int.TryParse(all.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0
            ? v
            : fallback;
}
