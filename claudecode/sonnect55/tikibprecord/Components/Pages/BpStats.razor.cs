using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Core.Application.Stats;
using tikibprecord.Services;
using tikibprecord.ViewModels;

namespace tikibprecord.Components.Pages;

public partial class BpStats
{
    [Inject] private BpStatsViewModel VM { get; set; } = default!;
    [Inject] private RecordChangeNotifier Notifier { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<BpStats> Logger { get; set; } = default!;

    private BpSummary S => VM.Summary;

    protected override async Task OnInitializedAsync()
    {
        Notifier.Changed += OnRecordsChangedAsync;
        await LoadAsync();
    }

    private async Task OnRecordsChangedAsync()
    {
        await LoadAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadAsync()
    {
        try
        {
            await VM.LoadAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError("통계 불러오기 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("통계를 불러오지 못했습니다.", Severity.Error);
        }
    }

    private static string Bp(double systolic, double diastolic) =>
        $"{Math.Round(systolic, MidpointRounding.AwayFromZero):0}/{Math.Round(diastolic, MidpointRounding.AwayFromZero):0}";

    private string BarWidth(StageShare stage) =>
        VM.MaxStageRatio <= 0
            ? "0%"
            : (stage.Ratio / VM.MaxStageRatio * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    public void Dispose() => Notifier.Changed -= OnRecordsChangedAsync;
}
