using Android.App;
using Android.Content;

namespace tikibprecord.Platforms.Android;

/// <summary>
/// Android 시스템 "파일 저장 위치 선택" 화면(SAF, ACTION_CREATE_DOCUMENT).
/// 사용자가 고른 위치(다운로드, SD카드, USB 등)에만 쓴다. 저장소 권한이 필요 없다.
/// </summary>
internal static class AndroidDocumentSaver
{
    private const int RequestCode = 0x4250; // 'BP'

    private static TaskCompletionSource<global::Android.Net.Uri?>? _pending;

    public static async Task<bool> SaveAsync(string fileName, string mimeType, byte[] content, CancellationToken ct)
    {
        var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("화면이 준비되지 않았습니다.");

        _pending?.TrySetResult(null);
        var pending = new TaskCompletionSource<global::Android.Net.Uri?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending = pending;

        var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType(mimeType);
        intent.PutExtra(Intent.ExtraTitle, fileName);
        activity.StartActivityForResult(intent, RequestCode);

        using var registration = ct.Register(() => pending.TrySetCanceled(ct));
        var uri = await pending.Task;
        if (uri is null)
        {
            return false;
        }

        await using var stream = activity.ContentResolver?.OpenOutputStream(uri, "wt")
            ?? throw new IOException("저장 위치를 열 수 없습니다.");
        await stream.WriteAsync(content, ct);
        await stream.FlushAsync(ct);
        return true;
    }

    /// <summary>MainActivity.OnActivityResult 에서 호출한다.</summary>
    public static void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode != RequestCode)
        {
            return;
        }
        var pending = _pending;
        _pending = null;
        pending?.TrySetResult(resultCode == Result.Ok ? data?.Data : null);
    }
}
