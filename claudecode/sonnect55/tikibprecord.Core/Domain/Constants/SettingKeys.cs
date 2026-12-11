namespace tikibprecord.Core.Domain.Constants;

/// <summary>TB_APP_SETTING 키와 기본값</summary>
public static class SettingKeys
{
    public const string LastBackupAt = "LAST_BACKUP_AT";
    public const string BackupRemindDays = "BACKUP_REMIND_DAYS";
    public const string BackupRemindCount = "BACKUP_REMIND_COUNT";
    public const string DefaultArm = "DEFAULT_ARM";
    public const string FontScale = "FONT_SCALE";
    public const string AlertTimes = "ALERT_TIMES";
    public const string ScreenSecure = "SCREEN_SECURE";

    /// <summary>최초 설치 시 넣는 기본값 (LAST_BACKUP_AT 은 넣지 않음 = 백업한 적 없음)</summary>
    public static IReadOnlyDictionary<string, string?> Defaults { get; } = new Dictionary<string, string?>
    {
        [BackupRemindDays] = "14",
        [BackupRemindCount] = "50",
        [DefaultArm] = null,
        [FontScale] = "NORMAL",
        [AlertTimes] = null,
        [ScreenSecure] = "N",
    };
}
