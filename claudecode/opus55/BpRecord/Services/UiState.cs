using BpRecord.Core.Common;
using BpRecord.Core.Models;
using BpRecord.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace BpRecord.Services;

/// <summary>화면 공통 상태와 오류 처리. 로그에는 예외 종류만 남기고 측정값은 남기지 않는다 (Rules §1-6).</summary>
public sealed class UiState(ISettingsRepository settings, IPlatformBridge platform, ToastService toast, ILogger<UiState> logger)
{
    public string FontScale { get; private set; } = FontScales.Normal;

    /// <summary>데이터가 바뀌었음을 알림 (배너 등 갱신용)</summary>
    public event Action? DataChanged;

    public void NotifyDataChanged() => DataChanged?.Invoke();

    public async Task ApplyStartupSettingsAsync(IJSRuntime js)
    {
        try
        {
            FontScale = await settings.GetAsync(SettingKeys.FontScale) ?? FontScales.Normal;
            await ApplyFontAsync(js);
            platform.SetSecureScreen(await settings.GetAsync(SettingKeys.SecureScreen) == "1");
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    public async Task SetFontScaleAsync(IJSRuntime js, string scale)
    {
        FontScale = scale;
        await settings.SetAsync(SettingKeys.FontScale, scale);
        await ApplyFontAsync(js);
    }

    private ValueTask ApplyFontAsync(IJSRuntime js) => js.InvokeVoidAsync("bp.setFontSize", FontScales.ToCssPx(FontScale));

    /// <summary>예외를 사용자 메시지로 바꿔 토스트로 보여준다.</summary>
    public void Report(Exception ex)
    {
        if (ex is UserFacingException ufe)
        {
            toast.Error(ufe.Message);
            return;
        }
        // 측정값이 들어 있을 수 있는 메시지·스택은 남기지 않는다.
        logger.LogError("Unhandled {ExceptionType}", ex.GetType().Name);
        toast.Error("오류가 발생했습니다. 다시 시도해 주세요.");
    }
}
