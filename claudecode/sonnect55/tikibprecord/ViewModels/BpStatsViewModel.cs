using tikibprecord.Core.Application.Records;
using tikibprecord.Core.Application.Stats;
using tikibprecord.Core.Application.UseCases;

namespace tikibprecord.ViewModels;

/// <summary>통계 화면 상태</summary>
public sealed class BpStatsViewModel(IBpRecordUseCase useCase, TimeProvider timeProvider)
{
    public static IReadOnlyList<RecordPeriod> Periods { get; } =
        [RecordPeriod.Days7, RecordPeriod.Days30, RecordPeriod.Days90, RecordPeriod.All, RecordPeriod.Custom];

    public RecordPeriod Period { get; private set; } = RecordPeriod.Days30;

    public DateTime? CustomFrom { get; private set; }

    public DateTime? CustomTo { get; private set; }

    public bool IsLoading { get; private set; }

    public bool ShowTable { get; set; }

    public BpSummary Summary { get; private set; } = BpStatistics.Summarize([]);

    public DateTime Today => timeProvider.GetLocalNow().DateTime.Date;

    /// <summary>단계 막대 길이 기준 (가장 많은 단계 = 100%)</summary>
    public double MaxStageRatio => Summary.Stages.Count == 0 ? 0 : Summary.Stages.Max(s => s.Ratio);

    public async Task SetPeriodAsync(RecordPeriod period)
    {
        Period = period;
        if (period == RecordPeriod.Custom && CustomFrom is null)
        {
            CustomFrom = Today.AddDays(-29);
            CustomTo = Today;
        }
        await LoadAsync();
    }

    public async Task SetCustomFromAsync(DateTime? date)
    {
        CustomFrom = date;
        await LoadAsync();
    }

    public async Task SetCustomToAsync(DateTime? date)
    {
        CustomTo = date;
        await LoadAsync();
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var (from, to) = PeriodRange.Resolve(Period, Today, CustomFrom, CustomTo);
            var items = await useCase.ListAsync(from, to);
            Summary = BpStatistics.Summarize(items.Select(x => x.Record));
        }
        finally
        {
            IsLoading = false;
        }
    }
}
