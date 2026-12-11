using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor;
using tikibprecord.Services;
using tikibprecord.ViewModels;

namespace tikibprecord.Components.Pages;

public partial class BpRecords
{
    [Inject] private BpRecordsViewModel VM { get; set; } = default!;
    [Inject] private RecordChangeNotifier Notifier { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<BpRecords> Logger { get; set; } = default!;

    /// <summary>"/records?kind=glucose" 로 들어오면 혈당 목록부터 보여 준다 (혈당 수정 후 돌아올 때).</summary>
    [SupplyParameterFromQuery(Name = "kind")]
    public string? KindQuery { get; set; }

    private bool IsBp => VM.Kind == EntryKind.Bp;

    private void SetKind(EntryKind kind) => VM.Kind = kind;

    protected override async Task OnInitializedAsync()
    {
        VM.Kind = KindQuery == "glucose" ? EntryKind.Glucose : EntryKind.Bp;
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
            Logger.LogError("기록 목록 불러오기 실패: {ErrorType}", ex.GetType().Name);
            Snackbar.Add("기록을 불러오지 못했습니다.", Severity.Error);
        }
    }

    public void Dispose() => Notifier.Changed -= OnRecordsChangedAsync;
}
