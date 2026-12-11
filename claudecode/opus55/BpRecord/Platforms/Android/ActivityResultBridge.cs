using Android.App;
using Android.Content;

namespace BpRecord.Droid;

/// <summary>StartActivityForResult → Task 변환 (SAF 저장/열기 대화상자용)</summary>
public static class ActivityResultBridge
{
    private static int _nextCode = 7100;
    private static readonly Dictionary<int, TaskCompletionSource<(Result Result, Intent? Data)>> Pending = [];

    public static Task<(Result Result, Intent? Data)> StartAsync(Intent intent)
    {
        var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("No activity");
        var code = Interlocked.Increment(ref _nextCode);
        var tcs = new TaskCompletionSource<(Result, Intent?)>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (Pending) Pending[code] = tcs;
#pragma warning disable CA1422 // StartActivityForResult: MAUI 수명주기 이벤트로 결과를 받는다
        activity.StartActivityForResult(intent, code);
#pragma warning restore CA1422
        return tcs.Task;
    }

    public static void OnResult(int requestCode, Result resultCode, Intent? data)
    {
        TaskCompletionSource<(Result, Intent?)>? tcs;
        lock (Pending)
        {
            if (!Pending.Remove(requestCode, out tcs)) return;
        }
        tcs.TrySetResult((resultCode, data));
    }
}
