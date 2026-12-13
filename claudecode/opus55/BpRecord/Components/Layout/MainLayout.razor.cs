using BpRecord.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace BpRecord.Components.Layout;

public partial class MainLayout
{
    [Inject] private UiState Ui { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    private ErrorBoundary? _boundary;
    private bool _drawerOpen;

    private void OpenDrawer() => _drawerOpen = true;

    protected override void OnParametersSet()
    {
        _boundary?.Recover();
        _drawerOpen = false; // 화면 이동 시 드로어 닫기
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await Ui.ApplyStartupSettingsAsync(JS);
    }
}
