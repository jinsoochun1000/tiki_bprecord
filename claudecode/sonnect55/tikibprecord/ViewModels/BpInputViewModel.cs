using tikibprecord.Core.Application.Input;
using tikibprecord.Core.Application.UseCases;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Enums;
using tikibprecord.Core.Domain.Services;

namespace tikibprecord.ViewModels;

/// <summary>입력 화면에서 무엇을 기록하는지</summary>
public enum EntryKind
{
    Bp,
    Glucose,
}

/// <summary>입력 화면 상태 (혈압 / 혈당 전환)</summary>
public sealed class BpInputViewModel(
    IBpEntryUseCase useCase,
    IGlucoseUseCase glucoseUseCase,
    IBackupUseCase backupUseCase,
    TimeProvider timeProvider)
{
    private MeasureArm? _defaultArm;

    public EntryKind Kind { get; private set; } = EntryKind.Bp;

    public BpEntryForm Form { get; } = new();

    public GlucoseEntryForm GlucoseForm { get; } = new();

    public GlucoseTiming GlucoseTiming { get; set; }

    public string? GlucoseMemo { get; set; }

    /// <summary>직전 혈당 기록 (빈 칸의 회색 참고값)</summary>
    public GlucoseRecord? LatestGlucose { get; private set; }

    /// <summary>마지막으로 저장한 혈당 기록</summary>
    public GlucoseRecord? LastSavedGlucose { get; private set; }

    /// <summary>직전 기록 (빈 칸의 회색 참고값)</summary>
    public BpRecord? Latest { get; private set; }

    /// <summary>빈 칸의 회색 참고값</summary>
    public (int Systolic, int Diastolic, int? Pulse)? Placeholder =>
        Latest is { } l ? (l.Systolic, l.Diastolic, l.Pulse) : null;

    /// <summary>null 이면 저장하는 순간의 현재 시각을 쓴다.</summary>
    public DateTime? MeasuredAtOverride { get; private set; }

    /// <summary>빠른 버튼으로 고른 "몇 분 전" (직접 선택 시 null)</summary>
    public int? QuickMinutesAgo { get; private set; } = 0;

    public MeasureArm? Arm { get; set; }

    public string? TimeTag { get; set; }

    public string? Memo { get; set; }

    public bool ShowOptional { get; set; }

    public bool ShowDateTimePicker { get; set; }

    public bool IsSaving { get; private set; }

    /// <summary>백업 알림 배너 상태</summary>
    public BackupStatus? BackupStatus { get; private set; }

    /// <summary>마지막으로 저장한 기록 (단계 배지 표시)</summary>
    public BpSaveResult? LastSaved { get; private set; }

    public DateTime Now => TrimSeconds(timeProvider.GetLocalNow().DateTime);

    public DateTime MeasuredAt => MeasuredAtOverride ?? Now;

    public bool CanSave => !IsSaving && (Kind == EntryKind.Bp ? Form.CanSave : GlucoseForm.CanSave);

    public async Task LoadAsync()
    {
        var defaults = await useCase.LoadDefaultsAsync();
        Latest = defaults.Latest;
        _defaultArm = defaults.DefaultArm;
        Arm ??= _defaultArm;
        LatestGlucose = await glucoseUseCase.GetLatestAsync();
        GlucoseTiming = GlucoseRules.SuggestTiming(Now.Hour);
        BackupStatus = await backupUseCase.GetStatusAsync();
    }

    /// <summary>혈압 ↔ 혈당 전환. 입력 중인 값은 각자 남겨 둔다.</summary>
    public void SetKind(EntryKind kind)
    {
        Kind = kind;
        ShowOptional = false;
    }

    public async Task<GlucoseRecord> SaveGlucoseAsync()
    {
        if (GlucoseForm.Value is not { } value || !GlucoseForm.CanSave || IsSaving)
        {
            throw new InvalidOperationException("저장할 수 없는 상태입니다.");
        }

        IsSaving = true;
        try
        {
            var saved = await glucoseUseCase.SaveAsync(new GlucoseEntryInput(MeasuredAt, value, GlucoseTiming, GlucoseMemo));
            LastSavedGlucose = saved;
            LatestGlucose = saved;
            GlucoseForm.Clear();
            GlucoseMemo = null;
            MeasuredAtOverride = null;
            QuickMinutesAgo = 0;
            ShowOptional = false;
            ShowDateTimePicker = false;
            GlucoseTiming = GlucoseRules.SuggestTiming(Now.Hour);
            BackupStatus = await backupUseCase.GetStatusAsync();
            return saved;
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>혈당 저장 취소. 성공하면 값·시점·메모를 다시 채운다.</summary>
    public async Task<bool> UndoGlucoseAsync(GlucoseRecord saved)
    {
        var undone = await glucoseUseCase.UndoSaveAsync(saved.Id);
        if (undone)
        {
            GlucoseForm.Fill(saved.Glucose);
            GlucoseTiming = saved.Timing;
            GlucoseMemo = saved.Memo;
            MeasuredAtOverride = saved.MeasuredAt;
            QuickMinutesAgo = null;
            LastSavedGlucose = null;
            LatestGlucose = await glucoseUseCase.GetLatestAsync();
        }
        return undone;
    }

    /// <summary>빠른 버튼: 0 = 지금, 10 = 10분 전 ...</summary>
    public void SetMinutesAgo(int minutes)
    {
        QuickMinutesAgo = minutes;
        MeasuredAtOverride = minutes == 0 ? null : Now.AddMinutes(-minutes);
        ShowDateTimePicker = false;
    }

    public void SetMeasuredDate(DateTime? date)
    {
        if (date is not { } d)
        {
            return;
        }
        var current = MeasuredAt;
        MeasuredAtOverride = d.Date + current.TimeOfDay;
        QuickMinutesAgo = null;
    }

    public void SetMeasuredTime(TimeSpan? time)
    {
        if (time is not { } t)
        {
            return;
        }
        var current = MeasuredAt;
        MeasuredAtOverride = current.Date + new TimeSpan(t.Hours, t.Minutes, 0);
        QuickMinutesAgo = null;
    }

    public async Task<BpSaveResult> SaveAsync()
    {
        if (!Form.CanSave || IsSaving)
        {
            throw new InvalidOperationException("저장할 수 없는 상태입니다.");
        }

        IsSaving = true;
        try
        {
            var result = await useCase.SaveAsync(new BpEntryInput(
                MeasuredAt,
                Form.Systolic!.Value,
                Form.Diastolic!.Value,
                Form.Pulse,
                Arm,
                TimeTag,
                Memo));

            LastSaved = result;
            Latest = new BpRecord
            {
                Id = result.Id,
                MeasuredAt = result.MeasuredAt,
                Systolic = result.Systolic,
                Diastolic = result.Diastolic,
                Pulse = result.Pulse,
            };
            ResetInputs();
            BackupStatus = await backupUseCase.GetStatusAsync();
            return result;
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>저장 취소. 성공하면 값을 다시 채워 바로 고칠 수 있게 한다.</summary>
    public async Task<bool> UndoAsync(BpSaveResult saved)
    {
        var undone = await useCase.UndoSaveAsync(saved.Id);
        if (undone)
        {
            Form.Fill(saved.Systolic, saved.Diastolic, saved.Pulse);
            MeasuredAtOverride = saved.MeasuredAt;
            QuickMinutesAgo = null;
            LastSaved = null;
            Latest = (await useCase.LoadDefaultsAsync()).Latest;
        }
        return undone;
    }

    private void ResetInputs()
    {
        Form.Clear();
        MeasuredAtOverride = null;
        QuickMinutesAgo = 0;
        Arm = _defaultArm;
        TimeTag = null;
        Memo = null;
        ShowOptional = false;
        ShowDateTimePicker = false;
    }

    private static DateTime TrimSeconds(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0);
}
