#if ANDROID
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
#endif

namespace tikibprecord;

public partial class App : Microsoft.Maui.Controls.Application
{
    public App()
    {
        InitializeComponent();
#if ANDROID
        // 키보드가 열리면 WebView 높이를 줄여 비밀번호·메모 입력칸과 확인 버튼이 가려지지 않게 한다.
        // (MAUI 기본값 Pan 은 WebView 안의 대화상자를 밀어 올리지 못한다)
        this.On<Microsoft.Maui.Controls.PlatformConfiguration.Android>().UseWindowSoftInputModeAdjust(WindowSoftInputModeAdjust.Resize);
#endif
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new MainPage()) { Title = "TIKI 혈압수첩" };
    }
}
