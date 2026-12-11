using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Services;
using tikibprecord.ViewModels;

namespace tikibprecord.Components.Pages;

public partial class BpRecordEdit
{
    private bool _loaded;

    [Parameter] public long Id { get; set; }

    [Inject] private BpRecordEditViewModel VM { get; set; } = default!;
    [Inject] private RecordChangeNotifier Notifier { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ILogger<BpRecordEdit> Logger { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await VM.LoadAsync(Id);
            _loaded = true;
        }
        catch (Exception ex)
        {
            Logger.LogError("기록 불러오기 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("기록을 불러오지 못했습니다.", Severity.Error);
        }
    }

    private async Task SaveAsync()
    {
        if (VM.Form.NeedsConfirmation)
        {
            var confirmed = await DialogService.ShowMessageBoxAsync(
                "값을 다시 확인해 주세요",
                $"수축기 {VM.Form.Systolic} / 이완기 {VM.Form.Diastolic} 이(가) 맞습니까?",
                yesText: "맞아요, 저장",
                cancelText: "다시 입력");
            if (confirmed != true)
            {
                return;
            }
        }

        try
        {
            if (await VM.SaveAsync())
            {
                Snackbar.Add("수정했습니다.", Severity.Success);
                await Notifier.NotifyAsync();
                Navigation.NavigateTo("/records");
            }
            else
            {
                Snackbar.Add("기록을 찾을 수 없습니다. 이미 삭제되었을 수 있습니다.", Severity.Warning);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("기록 수정 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("수정하지 못했습니다. 다시 시도해 주세요.", Severity.Error);
        }
    }

    private async Task DeleteAsync()
    {
        try
        {
            var deleted = await VM.DeleteAsync();
            if (deleted is null)
            {
                Snackbar.Add("기록을 찾을 수 없습니다. 이미 삭제되었을 수 있습니다.", Severity.Warning);
                return;
            }

            await Notifier.NotifyAsync();
            Navigation.NavigateTo("/records");
            Snackbar.Clear();
            Snackbar.Add($"삭제했습니다 · {DisplayFormat.Bp(deleted.Systolic, deleted.Diastolic)}", Severity.Normal, options =>
            {
                options.Action = "실행취소";
                options.ActionColor = MudBlazor.Color.Primary;
                options.VisibleStateDuration = 5000;
                options.RequireInteraction = false; // MudBlazor 9: Action이 있으면 기본값이 "닫을 때까지 유지"
                options.OnClick = _ => RestoreAsync(deleted);
            });
        }
        catch (Exception ex)
        {
            Logger.LogError("기록 삭제 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("삭제하지 못했습니다. 다시 시도해 주세요.", Severity.Error);
        }
    }

    /// <summary>스낵바 실행취소: 이 화면은 이미 떠났으므로 알림으로 목록을 갱신한다.</summary>
    private async Task RestoreAsync(BpRecord deleted)
    {
        try
        {
            await VM.RestoreAsync(deleted);
            await Notifier.NotifyAsync();
            Snackbar.Add("삭제를 취소했습니다.", Severity.Info);
        }
        catch (Exception ex)
        {
            Logger.LogError("삭제 취소 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("삭제를 취소하지 못했습니다.", Severity.Error);
        }
    }
}
