namespace tikibprecord;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();
	}

	/// <summary>글자 크기 설정(TextZoom)을 적용할 WebView</summary>
	internal Microsoft.AspNetCore.Components.WebView.Maui.BlazorWebView WebView => blazorWebView;
}
