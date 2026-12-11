using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using TikiBp.Application.Interfaces;
using TikiBp.Infrastructure;
using TikiBp.Presentation.Services;

namespace TikiBp.Presentation;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddMudServices();

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "tiki_bp.db3");
        builder.Services.AddInfrastructure(dbPath);
        builder.Services.AddScoped<IFileTransferService, MauiFileTransferService>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
