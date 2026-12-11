namespace BpRecord.Services;

public sealed record PickedFile(string FileName, byte[] Content);

/// <summary>Android 고유 기능 (SAF 파일 저장/열기, 알림, 화면 가리기). 구현: Platforms/Android/AndroidPlatformBridge.cs</summary>
public interface IPlatformBridge
{
    /// <summary>사용자가 위치를 고르는 저장 대화상자(SAF). 취소하면 false.</summary>
    Task<bool> SaveFileAsync(string suggestedName, string mimeType, byte[] content);

    /// <summary>사용자가 파일을 고르는 열기 대화상자(SAF). 취소하면 null.</summary>
    Task<PickedFile?> PickFileAsync();

    /// <summary>최근 앱 화면 가리기 (FLAG_SECURE)</summary>
    void SetSecureScreen(bool enabled);

    /// <summary>알림 권한 요청 (Android 13+). 허용되면 true.</summary>
    Task<bool> EnsureNotificationPermissionAsync();

    /// <summary>매일 측정 알림 예약 (빈 목록이면 모두 취소)</summary>
    void ScheduleDailyReminders(IReadOnlyList<TimeOnly> times);

    string AppVersion { get; }
}
