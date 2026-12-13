using MudBlazor;

namespace tikibprecord.Components.Layout;

public partial class MainLayout
{
    private bool _drawerOpen;

    // rules_uiux.md §2.1 토큰과 같은 값을 MudBlazor 테마에도 지정한다
    private readonly MudTheme _theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#2563EB",
            Secondary = "#0F172A",
            Info = "#0EA5E9",
            Success = "#16A34A",
            Warning = "#D97706",
            Error = "#DC2626",
            Background = "#F8FAFC",
            Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#0F172A",
            DrawerBackground = "#F8FAFC",
            TextPrimary = "#0F172A",
            TextSecondary = "#475569",
            LinesDefault = "#E2E8F0",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography
            {
                FontFamily = ["Pretendard Variable", "Pretendard", "-apple-system", "BlinkMacSystemFont", "Noto Sans KR", "sans-serif"],
            },
        },
    };

    private void ToggleDrawer() => _drawerOpen = !_drawerOpen;

    private void CloseDrawer() => _drawerOpen = false;
}
