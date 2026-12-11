using BpRecord.Core.Common;

namespace BpRecord.Core.Services;

public sealed record BackupReminder(bool Show, int? DaysSinceBackup, int NewRecords, bool NeverBackedUp);

/// <summary>
/// "백업 잊지 않기" 판단 (Rules §7.3): 마지막 백업 후 N일 경과 또는 신규 기록 50건 이상.
/// 한 번도 백업하지 않았으면 가장 오래된 기록의 생성 시각을 기준으로 같은 규칙을 적용한다.
/// </summary>
public static class BackupReminderPolicy
{
    public static BackupReminder Evaluate(
        string? lastBackupAt, string? oldestCreatedAt, int newRecordsSinceBackup, int remindDays, DateTime now)
    {
        var never = !DbTime.TryParse(lastBackupAt, out var last);
        if (never)
        {
            if (!DbTime.TryParse(oldestCreatedAt, out last))
                return new BackupReminder(false, null, 0, true); // 기록이 하나도 없음
        }

        var days = (int)Math.Floor((now - last).TotalDays);
        var show = days >= remindDays || newRecordsSinceBackup >= BackupDefaults.RemindNewRecords;
        return new BackupReminder(show, never ? null : days, newRecordsSinceBackup, never);
    }
}
