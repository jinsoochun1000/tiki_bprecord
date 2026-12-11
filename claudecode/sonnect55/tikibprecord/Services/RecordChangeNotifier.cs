namespace tikibprecord.Services;

/// <summary>
/// 다른 화면이나 스낵바 실행취소에서 기록이 바뀌었음을 알린다.
/// 목록·통계 화면이 구독해서 다시 불러온다.
/// </summary>
public sealed class RecordChangeNotifier
{
    public event Func<Task>? Changed;

    public async Task NotifyAsync()
    {
        if (Changed is { } handlers)
        {
            foreach (var handler in handlers.GetInvocationList().Cast<Func<Task>>())
            {
                await handler();
            }
        }
    }
}
