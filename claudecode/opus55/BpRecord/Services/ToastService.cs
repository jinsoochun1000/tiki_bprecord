namespace BpRecord.Services;

public sealed record ToastMessage(int Id, string Text, string? ActionLabel, Func<Task>? Action, bool IsError, (int Systolic, int Diastolic)? Bp = null);

/// <summary>"저장됨 · 실행취소" 같은 하단 알림 (기본 5초)</summary>
public sealed class ToastService
{
    public const int DefaultDurationMs = 5000;

    private int _seq;
    private CancellationTokenSource? _cts;

    public ToastMessage? Current { get; private set; }
    public event Action? Changed;

    public void Show(string text, string? actionLabel = null, Func<Task>? action = null,
        (int Systolic, int Diastolic)? bp = null, int durationMs = DefaultDurationMs) =>
        Set(new ToastMessage(++_seq, text, actionLabel, action, false, bp), durationMs);

    public void Error(string text) => Set(new ToastMessage(++_seq, text, null, null, true), DefaultDurationMs);

    public async Task RunActionAsync()
    {
        var t = Current;
        Hide();
        if (t?.Action is not null) await t.Action();
    }

    public void Hide()
    {
        _cts?.Cancel();
        Current = null;
        Changed?.Invoke();
    }

    private void Set(ToastMessage msg, int durationMs)
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();
        Current = msg;
        Changed?.Invoke();
        _ = HideLaterAsync(msg.Id, durationMs, cts.Token);
    }

    private async Task HideLaterAsync(int id, int ms, CancellationToken ct)
    {
        try { await Task.Delay(ms, ct); }
        catch (TaskCanceledException) { return; }
        if (Current?.Id == id)
        {
            Current = null;
            Changed?.Invoke();
        }
    }
}
