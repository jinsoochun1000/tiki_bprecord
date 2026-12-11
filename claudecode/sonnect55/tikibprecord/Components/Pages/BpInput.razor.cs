using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.ViewModels;

namespace tikibprecord.Components.Pages;

public partial class BpInput
{
    private static readonly int[] QuickMinutes = [0, 10, 30];
    private static readonly string[] DayNames = ["일", "월", "화", "수", "목", "금", "토"];
    private static readonly CultureInfo Korean = new("ko-KR");

    [Inject]
    private BpInputViewModel VM { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ILogger<BpInput> Logger { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await VM.LoadAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError("직전 기록 불러오기 실패: {ErrorType}", ex.GetType().Name);
        }
    }

    private bool IsBp => VM.Kind == EntryKind.Bp;

    private Task SaveAsync() => IsBp ? SaveBpAsync() : SaveGlucoseAsync();

    private async Task SaveGlucoseAsync()
    {
        if (!VM.CanSave)
        {
            return;
        }

        if (VM.GlucoseForm.NeedsConfirmation)
        {
            var confirmed = await DialogService.ShowMessageBoxAsync(
                "값을 다시 확인해 주세요",
                $"혈당 {VM.GlucoseForm.Value} mg/dL 이(가) 맞습니까?",
                yesText: "맞아요, 저장",
                cancelText: "다시 입력");
            if (confirmed != true)
            {
                return;
            }
        }

        try
        {
            var saved = await VM.SaveGlucoseAsync();
            Snackbar.Clear();
            Snackbar.Add($"저장했습니다 · 혈당 {saved.Glucose}", Severity.Success, options =>
            {
                options.Action = "실행취소";
                options.ActionColor = MudBlazor.Color.Primary;
                options.VisibleStateDuration = 5000;
                options.RequireInteraction = false;
                options.OnClick = _ => UndoGlucoseAsync(saved);
            });
        }
        catch (Exception ex)
        {
            Logger.LogError("혈당 저장 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("저장하지 못했습니다. 다시 시도해 주세요.", Severity.Error);
        }
    }

    private async Task UndoGlucoseAsync(GlucoseRecord saved)
    {
        try
        {
            if (await VM.UndoGlucoseAsync(saved))
            {
                Snackbar.Add("저장을 취소했습니다. 값을 고친 뒤 다시 저장하세요.", Severity.Info);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("혈당 저장 취소 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("저장을 취소하지 못했습니다.", Severity.Error);
        }
        await InvokeAsync(StateHasChanged);
    }

    private async Task SaveBpAsync()
    {
        if (!VM.CanSave)
        {
            return;
        }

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
            var saved = await VM.SaveAsync();
            Snackbar.Clear(); // 실행취소는 가장 최근 저장 1건만 의미가 있다
            Snackbar.Add($"저장했습니다 · {saved.Systolic}/{saved.Diastolic}", Severity.Success, options =>
            {
                options.Action = "실행취소";
                options.ActionColor = MudBlazor.Color.Primary;
                options.VisibleStateDuration = 5000;
                options.RequireInteraction = false; // MudBlazor 9: Action이 있으면 기본값이 "닫을 때까지 유지"
                options.OnClick = _ => UndoAsync(saved);
            });
        }
        catch (Exception ex)
        {
            Logger.LogError("혈압 저장 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("저장하지 못했습니다. 다시 시도해 주세요.", Severity.Error);
        }
    }

    private async Task UndoAsync(BpSaveResult saved)
    {
        try
        {
            if (await VM.UndoAsync(saved))
            {
                Snackbar.Add("저장을 취소했습니다. 값을 고친 뒤 다시 저장하세요.", Severity.Info);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError("저장 취소 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("저장을 취소하지 못했습니다.", Severity.Error);
        }
        await InvokeAsync(StateHasChanged);
    }

    private static string FormatMeasuredAt(DateTime value) =>
        $"{value.Month}월 {value.Day}일 ({DayNames[(int)value.DayOfWeek]}) {value:HH:mm}";
}
