using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Services;

namespace tikibprecord.Components;

/// <summary>DB 마이그레이션이 끝난 뒤에 화면(Router)을 보여준다.</summary>
public partial class Routes
{
    private enum InitState
    {
        Loading,
        Ready,
        Failed,
    }

    private InitState _state = InitState.Loading;

    [Inject]
    private IDatabaseInitializer DatabaseInitializer { get; set; } = default!;

    [Inject]
    private ISettingsUseCase Settings { get; set; } = default!;

    [Inject]
    private IDisplayService Display { get; set; } = default!;

    [Inject]
    private ILogger<Routes> Logger { get; set; } = default!;

    protected override Task OnInitializedAsync() => InitializeDatabaseAsync();

    private async Task InitializeDatabaseAsync()
    {
        _state = InitState.Loading;
        try
        {
            await DatabaseInitializer.InitializeAsync();
            _state = InitState.Ready;
        }
        catch (Exception ex)
        {
            // 측정값이 섞일 수 있는 메시지는 남기지 않고 오류 종류만 기록한다
            Logger.LogError("DB 초기화 실패: {ErrorType}", ex.GetType().Name);
            _state = InitState.Failed;
            return;
        }

        await ApplyDisplaySettingsAsync();
    }

    /// <summary>저장된 화면 설정(글자 크기, 최근 앱 화면 가리기)을 시작할 때 적용한다.</summary>
    private async Task ApplyDisplaySettingsAsync()
    {
        try
        {
            var prefs = await Settings.GetAsync();
            Display.ApplyFontScale(prefs.FontScale);
            Display.ApplyScreenSecure(prefs.ScreenSecure);
        }
        catch (Exception ex)
        {
            Logger.LogError("화면 설정 적용 실패: {ErrorType}", ex.GetType().Name);
        }
    }
}
