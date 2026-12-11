using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Core.Application.Stats;
using tikibprecord.Services;
using tikibprecord.ViewModels;

namespace tikibprecord.Components.Pages;

public partial class Clinic : IDisposable
{
    private bool _loaded;

    [Inject] private ClinicViewModel VM { get; set; } = default!;
    [Inject] private RecordChangeNotifier Notifier { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<Clinic> Logger { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        Notifier.Changed += OnRecordsChangedAsync;
        await LoadAsync(VM.LoadAsync);
    }

    public void Dispose() => Notifier.Changed -= OnRecordsChangedAsync;

    private Task SetDaysAsync(int days) => LoadAsync(() => VM.SetDaysAsync(days));

    private async Task OnRecordsChangedAsync()
    {
        await LoadAsync(VM.LoadAsync);
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadAsync(Func<Task> load)
    {
        try
        {
            await load();
            _loaded = true;
        }
        catch (Exception ex)
        {
            Logger.LogError("진료용 보기 불러오기 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("기록을 불러오지 못했습니다.", Severity.Error);
        }
    }

    private static string Bp(double systolic, double diastolic) =>
        $"{Math.Round(systolic).ToString(CultureInfo.InvariantCulture)}/{Math.Round(diastolic).ToString(CultureInfo.InvariantCulture)}";

    /// <summary>표 안 일시: 기간 머리글에 연도가 있으므로 월-일 시:분만</summary>
    private static string Short(DateTime value) => value.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static string AverageText(BpAverage? average) =>
        average is { } a ? $"{Bp(a.Systolic, a.Diastolic)} mmHg ({a.Count}회)" : "기록 없음";
}
