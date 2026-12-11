namespace BpRecord.Core.Models;

/// <summary>APP_SETTING.SETTING_KEY 목록</summary>
public static class SettingKeys
{
    public const string LastBackupAt = "LAST_BACKUP_AT";
    public const string BackupRemindDays = "BACKUP_REMIND_DAYS";
    public const string DefaultArm = "DEFAULT_ARM";
    public const string FontScale = "FONT_SCALE";
    /// <summary>"M=HH:mm,E=HH:mm" (아침/저녁, 꺼진 항목은 생략) — 비어 있으면 알림 끔</summary>
    public const string AlertTimes = "ALERT_TIMES";
    /// <summary>"1" 이면 최근 앱 화면 가리기(FLAG_SECURE)</summary>
    public const string SecureScreen = "SECURE_SCREEN";
    public const string LastGlucoseTiming = "LAST_GLUCOSE_TIMING";

    /// <summary>
    /// 백업 파일에 넣지 않는 키. 백업 시각은 기기별 상태이므로 복원하면 알림 판단이 틀어진다.
    /// </summary>
    public static readonly IReadOnlySet<string> NotExported = new HashSet<string> { LastBackupAt };
}

public static class FontScales
{
    public const string Normal = "NORMAL";
    public const string Large = "LARGE";
    public const string XLarge = "XLARGE";

    public static string ToCssPx(string? scale) => scale switch
    {
        Large => "21px",
        XLarge => "24px",
        _ => "18px",
    };
}
