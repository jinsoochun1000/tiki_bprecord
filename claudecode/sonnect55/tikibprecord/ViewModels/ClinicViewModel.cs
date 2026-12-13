using tikibprecord.Core.Application.Records;
using tikibprecord.Core.Application.Stats;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Entities;

namespace tikibprecord.ViewModels;

/// <summary>진료용 보기: 진료실에서 의사에게 보여 줄 기간 요약</summary>
public sealed class ClinicViewModel(IBpRecordUseCase bpUseCase, IGlucoseUseCase glucoseUseCase, TimeProvider timeProvider)
{
    public static IReadOnlyList<int> DayOptions { get; } = [14, 30, 90];

    public int Days { get; private set; } = 30;

    public bool IsLoading { get; private set; }

    public DateTime From { get; private set; }

    public DateTime To { get; private set; }

    public BpSummary Bp { get; private set; } = BpStatistics.Summarize([]);

    public IReadOnlyList<BpRecordView> BpRecords { get; private set; } = [];

    public IReadOnlyList<GlucoseRecord> GlucoseRecords { get; private set; } = [];

    public IReadOnlyList<GlucoseTimingSummary> GlucoseByTiming { get; private set; } = [];

    public DateTime Today => timeProvider.GetLocalNow().DateTime.Date;

    public async Task SetDaysAsync(int days)
    {
        if (!DayOptions.Contains(days))
        {
            throw new ArgumentOutOfRangeException(nameof(days));
        }

        Days = days;
        await LoadAsync();
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var today = Today;
            From = today.AddDays(-(Days - 1));
            To = today.AddDays(1).AddSeconds(-1);

            BpRecords = await bpUseCase.ListAsync(From, To);
            Bp = BpStatistics.Summarize(BpRecords.Select(x => x.Record));
            GlucoseRecords = await glucoseUseCase.ListAsync(From, To);
            GlucoseByTiming = GlucoseStatistics.ByTiming(GlucoseRecords);
        }
        finally
        {
            IsLoading = false;
        }
    }
}
