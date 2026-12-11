using BpRecord.Core.Data;
using BpRecord.Core.Repositories;
using BpRecord.Core.Services;
using BpRecord.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;

namespace BpRecord;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureLifecycleEvents(events =>
            {
#if ANDROID
                events.AddAndroid(android => android.OnActivityResult(
                    (activity, requestCode, resultCode, data) =>
                        Droid.ActivityResultBridge.OnResult(requestCode, resultCode, data)));
#endif
            });

        builder.Services.AddMauiBlazorWebView();

        // Rules §3: AppDatabase·Repository·Service 는 Singleton
        builder.Services.AddSingleton(_ => new AppDatabase(Path.Combine(FileSystem.AppDataDirectory, "bprecord.db3")));
        builder.Services.AddSingleton<IBpRepository, BpRepository>();
        builder.Services.AddSingleton<IGlucoseRepository, GlucoseRepository>();
        builder.Services.AddSingleton<ISettingsRepository, SettingsRepository>();
        builder.Services.AddSingleton<BackupService>();

        builder.Services.AddSingleton<ToastService>();
        builder.Services.AddSingleton<UiState>();
#if ANDROID
        builder.Services.AddSingleton<IPlatformBridge, Droid.AndroidPlatformBridge>();
#endif

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    /// <summary>교체 복원 직전 자동 임시 백업 폴더 (앱 전용 저장소, 클라우드 백업 제외)</summary>
    public static string AutoBackupDir => Path.Combine(FileSystem.AppDataDirectory, BackupService.AutoBackupFolderName);
}
