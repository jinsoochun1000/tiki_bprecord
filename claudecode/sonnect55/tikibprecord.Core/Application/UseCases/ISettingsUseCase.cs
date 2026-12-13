using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Application.UseCases;

/// <summary>설정 화면 값 (DB 문자열을 해석한 결과)</summary>
public sealed record AppPreferences(
    int BackupRemindDays,
    int BackupRemindCount,
    MeasureArm? DefaultArm,
    FontScale FontScale,
    bool ScreenSecure,
    DateTime? LastBackupAt);

public interface ISettingsUseCase
{
    Task<AppPreferences> GetAsync(CancellationToken ct = default);

    /// <summary>허용 값(<see cref="SettingsUseCase.RemindDayOptions"/>) 밖이면 <see cref="ArgumentOutOfRangeException"/>.</summary>
    Task SetBackupRemindDaysAsync(int days, CancellationToken ct = default);

    Task SetBackupRemindCountAsync(int count, CancellationToken ct = default);

    Task SetDefaultArmAsync(MeasureArm? arm, CancellationToken ct = default);

    Task SetFontScaleAsync(FontScale scale, CancellationToken ct = default);

    Task SetScreenSecureAsync(bool enabled, CancellationToken ct = default);
}
