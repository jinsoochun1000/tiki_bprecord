using Android.App;
using Android.Content;
using Android.Provider;
using Android.Views;
using BpRecord.Core.Common;
using BpRecord.Services;

namespace BpRecord.Droid;

/// <summary>
/// Android 구현. 파일 저장/열기는 SAF(ACTION_CREATE_DOCUMENT / ACTION_OPEN_DOCUMENT)를 직접 사용해
/// 저장소 권한 없이 사용자가 고른 위치에만 쓰고 읽는다 (Rules 컨셉 2, §7).
/// </summary>
public sealed class AndroidPlatformBridge : IPlatformBridge
{
    private const long MaxImportBytes = 50L * 1024 * 1024;

    public string AppVersion => AppInfo.Current.VersionString;

    public async Task<bool> SaveFileAsync(string suggestedName, string mimeType, byte[] content)
    {
        var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType(mimeType);
        intent.PutExtra(Intent.ExtraTitle, suggestedName);

        var (result, data) = await ActivityResultBridge.StartAsync(intent);
        if (result != Result.Ok || data?.Data is not { } uri) return false;

        var resolver = Platform.AppContext.ContentResolver!;
        await using (var stream = resolver.OpenOutputStream(uri, "wt")
                                  ?? throw new UserFacingException("파일을 저장하지 못했습니다."))
        {
            await stream.WriteAsync(content);
            await stream.FlushAsync();
        }
        return true;
    }

    public async Task<PickedFile?> PickFileAsync()
    {
        var intent = new Intent(Intent.ActionOpenDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("*/*"); // .bpbak 은 MIME 이 없으므로 전체 허용 후 내용으로 판별

        var (result, data) = await ActivityResultBridge.StartAsync(intent);
        if (result != Result.Ok || data?.Data is not { } uri) return null;

        var resolver = Platform.AppContext.ContentResolver!;
        var name = "backup";
        using (var cursor = resolver.Query(uri, [IOpenableColumns.DisplayName, IOpenableColumns.Size], null, null, null))
        {
            if (cursor is not null && cursor.MoveToFirst())
            {
                name = cursor.GetString(0) ?? name;
                if (!cursor.IsNull(1) && cursor.GetLong(1) > MaxImportBytes)
                    throw new UserFacingException("파일이 너무 큽니다. 혈압수첩 백업 파일을 선택해 주세요.");
            }
        }

        await using var input = resolver.OpenInputStream(uri) ?? throw new UserFacingException("파일을 열지 못했습니다.");
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer)) > 0)
        {
            ms.Write(buffer, 0, read);
            if (ms.Length > MaxImportBytes)
                throw new UserFacingException("파일이 너무 큽니다. 혈압수첩 백업 파일을 선택해 주세요.");
        }
        return new PickedFile(name, ms.ToArray());
    }

    public void SetSecureScreen(bool enabled) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var window = Platform.CurrentActivity?.Window;
            if (window is null) return;
            if (enabled) window.SetFlags(WindowManagerFlags.Secure, WindowManagerFlags.Secure);
            else window.ClearFlags(WindowManagerFlags.Secure);
        });

    public async Task<bool> EnsureNotificationPermissionAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33)) return true;
        var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
        if (status != PermissionStatus.Granted)
            status = await Permissions.RequestAsync<Permissions.PostNotifications>();
        return status == PermissionStatus.Granted;
    }

    public void ScheduleDailyReminders(IReadOnlyList<TimeOnly> times) =>
        ReminderScheduler.Schedule(Platform.AppContext, times);
}
