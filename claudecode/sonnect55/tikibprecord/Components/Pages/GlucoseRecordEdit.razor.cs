using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Services;
using tikibprecord.ViewModels;

namespace tikibprecord.Components.Pages;

public partial class GlucoseRecordEdit
{
    private const string ListHref = "/records?kind=glucose";

    private bool _loaded;

    [Parameter] public long Id { get; set; }

    [Inject] private GlucoseRecordEditViewModel VM { get; set; } = default!;
    [Inject] private RecordChangeNotifier Notifier { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ILogger<GlucoseRecordEdit> Logger { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await VM.LoadAsync(Id);
            _loaded = true;
        }
        catch (Exception ex)
        {
            Logger.LogError("혈당 기록 불러오기 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("기록을 불러오지 못했습니다.", Severity.Error);
        }
    }

    private async Task SaveAsync()
    {
        if (VM.Form.NeedsConfirmation)
        {
            var confirmed = await DialogService.ShowMessageBoxAsync(
                "값을 다시 확인해 주세요",
                $"혈당 {VM.Form.Value} mg/dL 이(가) 맞습니까?",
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
                Navigation.NavigateTo(ListHref);
            }
            else
            {
                Snackbar.Add("기록을 찾을 수 없습니다. 이미 삭제되었을 수 있습니다.", Severity.Warning);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("혈당 기록 수정 실패: {ErrorType}", ex.GetType().Name);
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
            Navigation.NavigateTo(ListHref);
            Snackbar.Clear();
            Snackbar.Add($"삭제했습니다 · 혈당 {deleted.Glucose}", Severity.Normal, options =>
            {
                options.Action = "실행취소";
                options.ActionColor = MudBlazor.Color.Primary;
                options.VisibleStateDuration = 1500;
                options.RequireInteraction = false;
                options.OnClick = _ => RestoreAsync(deleted);
            });
        }
        catch (Exception ex)
        {
            Logger.LogError("혈당 기록 삭제 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("삭제하지 못했습니다. 다시 시도해 주세요.", Severity.Error);
        }
    }

    private async Task RestoreAsync(GlucoseRecord deleted)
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
