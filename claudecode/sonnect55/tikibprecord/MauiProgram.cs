using Microsoft.Extensions.Logging;
using MudBlazor;
using MudBlazor.Services;
using tikibprecord.Core.Application.Interfaces;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Infrastructure;
using tikibprecord.Services;
using tikibprecord.ViewModels;

namespace tikibprecord;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddMudServices(config =>
        {
            config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.TopCenter;
            config.SnackbarConfiguration.PreventDuplicates = false;
            config.SnackbarConfiguration.VisibleStateDuration = 3000;
        });

        builder
            .ConfigureServices()
            .ConfigureViewModels();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    /// <summary>UseCase, DbContextFactory, Repository, DeviceService 등록</summary>
    private static MauiAppBuilder ConfigureServices(this MauiAppBuilder builder)
    {
        // 앱 전용 저장소에만 DB 를 둔다 (Android 자동 백업은 Manifest 에서 차단)
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "tikibprecord.db3");
        builder.Services.AddInfrastructure(databasePath);

        builder.Services.AddScoped<IBpEntryUseCase, BpEntryUseCase>();
        builder.Services.AddScoped<IBpRecordUseCase, BpRecordUseCase>();

        builder.Services.AddScoped<IGlucoseUseCase, GlucoseUseCase>();
        builder.Services.AddScoped<ISettingsUseCase, SettingsUseCase>();
        builder.Services.AddScoped<IBackupUseCase, BackupUseCase>();

        builder.Services.AddSingleton<RecordChangeNotifier>();
        builder.Services.AddSingleton<IFileService, FileService>();
        builder.Services.AddSingleton<IInternalBackupStore, InternalBackupStore>();
        builder.Services.AddSingleton<IDisplayService, DisplayService>();

        return builder;
    }

    /// <summary>ViewModel 등록 (AddTransient 기본)</summary>
    private static MauiAppBuilder ConfigureViewModels(this MauiAppBuilder builder)
    {
        builder.Services.AddTransient<BpInputViewModel>();
        builder.Services.AddTransient<BpRecordsViewModel>();
        builder.Services.AddTransient<BpRecordEditViewModel>();
        builder.Services.AddTransient<BpStatsViewModel>();
        builder.Services.AddTransient<BackupViewModel>();
        builder.Services.AddTransient<GlucoseRecordEditViewModel>();
        builder.Services.AddTransient<ClinicViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        return builder;
    }
}
