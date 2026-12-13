using tikibprecord.Core.Application.Input;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.ViewModels;

/// <summary>혈당 기록 수정 화면 상태</summary>
public sealed class GlucoseRecordEditViewModel(IGlucoseUseCase useCase, TimeProvider timeProvider)
{
    private GlucoseRecord? _original;

    public GlucoseEntryForm Form { get; } = new();

    public bool NotFound { get; private set; }

    public bool IsBusy { get; private set; }

    public DateTime MeasuredAt { get; private set; }

    public GlucoseTiming Timing { get; set; }

    public string? Memo { get; set; }

    public DateTime Today => timeProvider.GetLocalNow().DateTime.Date;

    /// <summary>수정 전 값 (값을 지웠을 때 회색으로 보여 준다)</summary>
    public int? Placeholder => _original?.Glucose;

    public bool CanSave => Form.CanSave && !IsBusy && !NotFound;

    public async Task LoadAsync(long id)
    {
        _original = await useCase.GetAsync(id);
        if (_original is null)
        {
            NotFound = true;
            return;
        }

        Form.Fill(_original.Glucose);
        MeasuredAt = _original.MeasuredAt;
        Timing = _original.Timing;
        Memo = _original.Memo;
    }

    public void SetDate(DateTime? date)
    {
        if (date is { } d)
        {
            MeasuredAt = d.Date + MeasuredAt.TimeOfDay;
        }
    }

    public void SetTime(TimeSpan? time)
    {
        if (time is { } t)
        {
            MeasuredAt = MeasuredAt.Date + new TimeSpan(t.Hours, t.Minutes, 0);
        }
    }

    public async Task<bool> SaveAsync()
    {
        if (_original is null || !Form.CanSave)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            return await useCase.UpdateAsync(_original.Id,
                new GlucoseEntryInput(MeasuredAt, Form.Value!.Value, Timing, Memo));
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<GlucoseRecord?> DeleteAsync()
    {
        if (_original is null)
        {
            return null;
        }

        IsBusy = true;
        try
        {
            return await useCase.DeleteAsync(_original.Id);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public Task RestoreAsync(GlucoseRecord deleted) => useCase.RestoreAsync(deleted);
}
