using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Services;

/// <summary>화면 표시 설정 (최근 앱 화면 가리기, 글자 크기)을 플랫폼에 적용한다.</summary>
public interface IDisplayService
{
    /// <summary>켜면 FLAG_SECURE: 최근 앱 목록 미리보기와 화면 캡처가 가려진다.</summary>
    void ApplyScreenSecure(bool enabled);

    void ApplyFontScale(FontScale scale);
}

public sealed class DisplayService : IDisplayService
{
    public static int ToTextZoom(FontScale scale) => scale switch
    {
        FontScale.Large => 115,
        FontScale.ExtraLarge => 130,
        _ => 100,
    };

    public void ApplyScreenSecure(bool enabled)
    {
#if ANDROID
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var window = Platform.CurrentActivity?.Window;
            if (window is null)
            {
                return;
            }

            if (enabled)
            {
                window.SetFlags(Android.Views.WindowManagerFlags.Secure, Android.Views.WindowManagerFlags.Secure);
            }
            else
            {
                window.ClearFlags(Android.Views.WindowManagerFlags.Secure);
            }
        });
#endif
    }

    public void ApplyFontScale(FontScale scale)
    {
#if ANDROID
        var zoom = ToTextZoom(scale);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var page = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page as MainPage;
            if (page?.WebView.Handler?.PlatformView is Android.Webkit.WebView webView)
            {
                webView.Settings.TextZoom = zoom;
            }
        });
#endif
    }
}
