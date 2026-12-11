using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.ViewModels;
using C = tikibprecord.Core.Domain.Constants.BpStageCriteria;

namespace tikibprecord.Components.Pages;

public partial class Settings
{
    /// <summary>기준값 안내 (값은 BpStageCriteria 에서만 가져온다)</summary>
    private static readonly (BpStage Stage, string Text)[] CriteriaRows =
    [
        (BpStage.Normal, $"수축기 {C.SystolicElevated} 미만 그리고 이완기 {C.DiastolicPreHypertension} 미만"),
        (BpStage.Elevated, $"수축기 {C.SystolicElevated}–{C.SystolicPreHypertension - 1} 그리고 이완기 {C.DiastolicPreHypertension} 미만"),
        (BpStage.PreHypertension, $"수축기 {C.SystolicPreHypertension}–{C.SystolicStage1 - 1} 또는 이완기 {C.DiastolicPreHypertension}–{C.DiastolicStage1 - 1}"),
        (BpStage.Stage1, $"수축기 {C.SystolicStage1}–{C.SystolicStage2 - 1} 또는 이완기 {C.DiastolicStage1}–{C.DiastolicStage2 - 1}"),
        (BpStage.Stage2, $"수축기 {C.SystolicStage2} 이상 또는 이완기 {C.DiastolicStage2} 이상"),
    ];

    [Inject] private SettingsViewModel VM { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Settings> Logger { get; set; } = default!;

    protected override Task OnInitializedAsync() => RunAsync(VM.LoadAsync);

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Logger.LogError("설정 처리 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("설정을 저장하지 못했습니다. 다시 시도해 주세요.", Severity.Error);
        }
    }
}
