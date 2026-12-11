namespace BpRecord.Core.Common;

/// <summary>
/// 측정값 유효범위. DDL(001_init.sql)의 CHECK 와 반드시 같아야 한다 (테스트로 확인).
/// </summary>
public static class Limits
{
    public const int SystolicMin = 50;
    public const int SystolicMax = 260;
    public const int DiastolicMin = 30;
    public const int DiastolicMax = 160;
    public const int PulseMin = 30;
    public const int PulseMax = 220;
    public const int GlucoseMin = 20;
    public const int GlucoseMax = 600;

    /// <summary>입력 칸 최대 자릿수</summary>
    public const int MaxDigits = 3;

    /// <summary>메모 최대 글자 수 (UI 제한)</summary>
    public const int MemoMaxLength = 200;
}

/// <summary>
/// 범위 안이지만 "값을 다시 확인해 주세요" 확인을 1회 받는 기준 (Rules §5-8).
/// </summary>
public static class ConfirmThresholds
{
    public const int SystolicAtOrAbove = 180;
    public const int SystolicBelow = 80;
    public const int DiastolicAtOrAbove = 110;
    public const int PulseAtOrAbove = 150;
    public const int PulseBelow = 40;
    public const int GlucoseAtOrAbove = 400;
    public const int GlucoseBelow = 50;
}

/// <summary>백업 알림 기본값 (Rules §7.3). 실제 주기는 APP_SETTING.BACKUP_REMIND_DAYS.</summary>
public static class BackupDefaults
{
    public const int RemindDays = 14;
    public const int RemindNewRecords = 50;
    public const int Pbkdf2Iterations = 200_000;
    public const int AutoBackupKeepCount = 3;
}
