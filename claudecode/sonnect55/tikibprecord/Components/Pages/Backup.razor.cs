using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Components.Shared;
using tikibprecord.Core.Application.Backup;
using tikibprecord.Services;
using tikibprecord.ViewModels;

namespace tikibprecord.Components.Pages;

public partial class Backup
{
    [Inject] private BackupViewModel VM { get; set; } = default!;
    [Inject] private RecordChangeNotifier Notifier { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ILogger<Backup> Logger { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await VM.LoadStatusAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError("백업 상태 불러오기 실패: {ErrorType}", ex.GetType().Name);
        }
    }

    private async Task ExportBackupAsync()
    {
        string? password = null;
        if (VM.EncryptExport)
        {
            password = await AskPasswordAsync("백업 비밀번호 정하기", confirm: true,
                "복원할 때 이 비밀번호가 필요합니다.");
            if (password is null)
            {
                return;
            }
        }

        try
        {
            if (await ShowBusyAsync(VM.ExportBackupAsync(password)))
            {
                Snackbar.Add("백업 파일을 저장했습니다.", Severity.Success);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("백업 저장 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("백업 파일을 저장하지 못했습니다. 다른 위치를 골라 다시 시도해 주세요.", Severity.Error);
        }
    }

    private async Task ExportCsvAsync()
    {
        try
        {
            if (await ShowBusyAsync(VM.ExportCsvAsync()))
            {
                Snackbar.Add("CSV 파일을 저장했습니다.", Severity.Success);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("CSV 저장 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("CSV 파일을 저장하지 못했습니다.", Severity.Error);
        }
    }

    private async Task PickAsync()
    {
        try
        {
            var picked = await VM.PickAsync();
            StateHasChanged(); // 파일 선택 동안 켠 진행 표시를 비밀번호 대화상자 전에 내린다
            if (!picked)
            {
                return;
            }

            string? password = null;
            if (VM.PickedIsEncrypted)
            {
                password = await AskPasswordAsync("백업 비밀번호", confirm: false, "이 파일은 비밀번호로 잠겨 있습니다.");
                if (password is null)
                {
                    VM.ClearImport();
                    return;
                }
            }

            await ShowBusyAsync(VM.ReadPickedAsync(password));
        }
        catch (BackupException ex)
        {
            VM.ClearImport();
            await DialogService.ShowMessageBoxAsync("가져올 수 없는 파일", ex.Message, yesText: "확인");
        }
        catch (Exception ex)
        {
            VM.ClearImport();
            Logger.LogError("백업 파일 읽기 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("파일을 읽지 못했습니다.", Severity.Error);
        }
    }

    private async Task ImportAsync()
    {
        if (VM.Mode == ImportMode.Replace)
        {
            var first = await DialogService.ShowMessageBoxAsync(
                "전체 교체",
                "지금 앱에 있는 기록을 모두 지우고 백업 파일 내용으로 바꿉니다. 바꾸기 직전 기록은 앱 안에 자동으로 백업해 둡니다.",
                yesText: "계속", cancelText: "취소");
            if (first != true)
            {
                return;
            }
            var second = await DialogService.ShowMessageBoxAsync(
                "정말 바꿀까요?",
                "지금 기록이 백업 파일 내용으로 바뀝니다.",
                yesText: "전체 교체", cancelText: "취소");
            if (second != true)
            {
                return;
            }
        }

        try
        {
            await ShowBusyAsync(VM.ImportAsync());
            await Notifier.NotifyAsync();
            Snackbar.Add("가져오기를 마쳤습니다.", Severity.Success);
        }
        catch (BackupException ex)
        {
            await DialogService.ShowMessageBoxAsync("가져오지 못했습니다", ex.Message, yesText: "확인");
        }
        catch (Exception ex)
        {
            Logger.LogError("가져오기 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("가져오지 못했습니다. 기존 기록은 바뀌지 않았습니다.", Severity.Error);
        }
    }

    /// <summary>
    /// 이벤트 처리기는 첫 await 에서만 자동으로 다시 그려진다. 대화상자 뒤에 시작한 작업도
    /// 진행 표시가 보이도록 작업을 시작(IsBusy=true)한 직후 직접 다시 그린다.
    /// </summary>
    private async Task<T> ShowBusyAsync<T>(Task<T> work)
    {
        StateHasChanged();
        return await work;
    }

    private async Task ShowBusyAsync(Task work)
    {
        StateHasChanged();
        await work;
    }

    private async Task<string?> AskPasswordAsync(string title, bool confirm, string message)
    {
        var parameters = new DialogParameters<PasswordDialog>
        {
            { x => x.Confirm, confirm },
            { x => x.Message, message },
        };
        var dialog = await DialogService.ShowAsync<PasswordDialog>(title, parameters,
            new DialogOptions { MaxWidth = MaxWidth.ExtraSmall, FullWidth = true });
        var result = await dialog.Result;
        return result is { Canceled: false, Data: string password } ? password : null;
    }
}
