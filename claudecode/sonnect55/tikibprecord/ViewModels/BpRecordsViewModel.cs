using tikibprecord.Core.Application.Records;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.ViewModels;

/// <summary>혈압 기록 목록 화면 상태</summary>
public sealed class BpRecordsViewModel(IBpRecordUseCase useCase, IGlucoseUseCase glucoseUseCase, TimeProvider timeProvider)
{
    public EntryKind Kind { get; set; } = EntryKind.Bp;

    public IReadOnlyList<GlucoseRecord> GlucoseItems { get; private set; } = [];

    public IReadOnlyList<DateGroup<GlucoseRecord>> GlucoseGroups { get; private set; } = [];

    public double? AverageGlucose => GlucoseItems.Count == 0 ? null : GlucoseItems.Average(x => x.Glucose);

    public double? AverageFastingGlucose
    {
        get
        {
            var fasting = GlucoseItems.Where(x => x.Timing == GlucoseTiming.Fasting).ToList();
            return fasting.Count == 0 ? null : fasting.Average(x => x.Glucose);
        }
    }

    public static IReadOnlyList<RecordPeriod> Periods { get; } =
        [RecordPeriod.Days7, RecordPeriod.Days30, RecordPeriod.Days90, RecordPeriod.All, RecordPeriod.Custom];

    public RecordPeriod Period { get; private set; } = RecordPeriod.Days30;

    public DateTime? CustomFrom { get; private set; }

    public DateTime? CustomTo { get; private set; }

    public bool IsLoading { get; private set; }

    public IReadOnlyList<BpRecordView> Items { get; private set; } = [];

    public IReadOnlyList<DateGroup<BpRecordView>> Groups { get; private set; } = [];

    public DateTime Today => timeProvider.GetLocalNow().DateTime.Date;

    public double? AverageSystolic => Items.Count == 0 ? null : Items.Average(x => x.Record.Systolic);

    public double? AverageDiastolic => Items.Count == 0 ? null : Items.Average(x => x.Record.Diastolic);

    public double? AveragePulse
    {
        get
        {
            var pulses = Items.Where(x => x.Record.Pulse.HasValue).Select(x => x.Record.Pulse!.Value).ToList();
            return pulses.Count == 0 ? null : pulses.Average();
        }
    }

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
            Items = await useCase.ListAsync(from, to);
            Groups = RecordGrouping.ByDate(Items, x => x.Record.MeasuredAt);
            GlucoseItems = await glucoseUseCase.ListAsync(from, to);
            GlucoseGroups = RecordGrouping.ByDate(GlucoseItems, x => x.MeasuredAt);
        }
        finally
        {
            IsLoading = false;
        }
    }
}
