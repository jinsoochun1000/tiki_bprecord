using Android.App;
using Android.Content;
using AndroidX.Core.App;

namespace BpRecord.Droid;

/// <summary>
/// R3 측정 알림: AlarmManager 로 하루 1회씩 예약 (네트워크·외부 패키지 불필요).
/// 정확한 알람 권한(SCHEDULE_EXACT_ALARM) 없이 SetAndAllowWhileIdle 로 예약하므로 수 분 늦을 수 있다.
/// 알림을 받으면 다음 날 같은 시각을 다시 예약한다. 재부팅 시 BootReceiver 가 복구한다.
/// 알림 내용에는 측정값을 넣지 않는다.
/// </summary>
public static class ReminderScheduler
{
    public const string ChannelId = "measure_reminder";
    private const string Prefs = "bp_reminders";
    private const string KeyTimes = "times";
    private const int MaxSlots = 4;
    private const int RequestCodeBase = 4100;
    internal const string ExtraSlot = "slot";

    public static void Schedule(Context context, IReadOnlyList<TimeOnly> times)
    {
        var prefs = context.GetSharedPreferences(Prefs, FileCreationMode.Private)!;
        prefs.Edit()!.PutString(KeyTimes, string.Join(',', times.Take(MaxSlots).Select(t => t.ToString("HH:mm"))))!.Apply();
        Reschedule(context);
    }

    public static IReadOnlyList<TimeOnly> LoadTimes(Context context)
    {
        var raw = context.GetSharedPreferences(Prefs, FileCreationMode.Private)!.GetString(KeyTimes, "") ?? "";
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => TimeOnly.TryParseExact(s, "HH:mm", out var t) ? t : (TimeOnly?)null)
            .Where(t => t.HasValue).Select(t => t!.Value).ToList();
    }

    public static void Reschedule(Context context)
    {
        var times = LoadTimes(context);
        for (var slot = 0; slot < MaxSlots; slot++)
        {
            if (slot < times.Count) ScheduleSlot(context, slot, times[slot]);
            else Cancel(context, slot);
        }
    }

    internal static void ScheduleNext(Context context, int slot)
    {
        var times = LoadTimes(context);
        if (slot < times.Count) ScheduleSlot(context, slot, times[slot]);
    }

    private static void ScheduleSlot(Context context, int slot, TimeOnly time)
    {
        var now = DateTime.Now;
        var next = now.Date + time.ToTimeSpan();
        if (next <= now.AddSeconds(30)) next = next.AddDays(1);
        var triggerAtMs = new DateTimeOffset(next).ToUnixTimeMilliseconds();

        var am = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        am.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMs, CreatePendingIntent(context, slot));
    }

    private static void Cancel(Context context, int slot)
    {
        var am = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        am.Cancel(CreatePendingIntent(context, slot));
    }

    private static PendingIntent CreatePendingIntent(Context context, int slot)
    {
        var intent = new Intent(context, typeof(ReminderReceiver));
        intent.PutExtra(ExtraSlot, slot);
        return PendingIntent.GetBroadcast(context, RequestCodeBase + slot, intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }

    internal static void ShowNotification(Context context)
    {
        EnsureChannel(context);

        var launch = context.PackageManager!.GetLaunchIntentForPackage(context.PackageName!)!;
        launch.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        var contentIntent = PendingIntent.GetActivity(context, 0, launch, PendingIntentFlags.Immutable);

        var builder = new NotificationCompat.Builder(context, ChannelId);
        builder.SetSmallIcon(Android.Resource.Drawable.IcLockIdleAlarm);
        builder.SetContentTitle("혈압 측정 시간입니다");
        builder.SetContentText("편안히 앉아 측정한 뒤 기록해 주세요.");
        builder.SetPriority(NotificationCompat.PriorityDefault);
        builder.SetContentIntent(contentIntent);
        builder.SetAutoCancel(true);
        var notification = builder.Build()!;

        NotificationManagerCompat.From(context)!.Notify(4000, notification);
    }

    private static void EnsureChannel(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var nm = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
        if (nm.GetNotificationChannel(ChannelId) is not null) return;
        nm.CreateNotificationChannel(new NotificationChannel(ChannelId, "측정 알림", NotificationImportance.Default)
        {
            Description = "아침·저녁 혈압 측정 시각 알림",
        });
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class ReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null) return;
        try
        {
            ReminderScheduler.ShowNotification(context);
        }
        catch (Java.Lang.SecurityException)
        {
            // 알림 권한이 꺼져 있으면 표시하지 않는다.
        }
        ReminderScheduler.ScheduleNext(context, intent?.GetIntExtra(ReminderScheduler.ExtraSlot, 0) ?? 0);
    }
}

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted])]
public sealed class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent?.Action != Intent.ActionBootCompleted) return;
        ReminderScheduler.Reschedule(context);
    }
}
