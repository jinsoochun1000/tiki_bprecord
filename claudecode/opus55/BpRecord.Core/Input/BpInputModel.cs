using BpRecord.Core.Common;

namespace BpRecord.Core.Input;

public enum BpField { Systolic, Diastolic, Pulse }

/// <summary>
/// 혈압 입력 칸 상태와 NumPad 규칙 (Rules §5). UI 와 분리해 단위 테스트한다.
/// </summary>
public sealed class BpInputModel
{
    private readonly Dictionary<BpField, string> _values = new()
    {
        [BpField.Systolic] = "",
        [BpField.Diastolic] = "",
        [BpField.Pulse] = "",
    };

    public BpField Active { get; private set; } = BpField.Systolic;

    public string this[BpField field] => _values[field];

    public string Systolic => _values[BpField.Systolic];
    public string Diastolic => _values[BpField.Diastolic];
    public string Pulse => _values[BpField.Pulse];

    /// <summary>
    /// 자동 다음 칸 이동 규칙: 첫 자리가 1·2 이면 3자리, 3~9 이면 2자리에서 완성.
    /// (수축기·이완기·심박수 모두 10~29 가 유효범위 밖이므로 성립)
    /// </summary>
    public static bool IsComplete(string digits) =>
        digits.Length switch
        {
            0 or 1 => false,
            2 => digits[0] >= '3',
            _ => true,
        };

    /// <summary>숫자 입력. 첫 자리 0 은 무시, 3자리를 넘지 않는다.</summary>
    public void PressDigit(int digit)
    {
        if (digit is < 0 or > 9) throw new ArgumentOutOfRangeException(nameof(digit));
        var cur = _values[Active];
        if (_replaceOnNextDigit)
        {
            // 값이 있는 칸을 직접 탭한 뒤 누르면 새로 입력
            _replaceOnNextDigit = false;
            cur = "";
        }
        if (cur.Length == 0 && digit == 0) return;
        if (IsComplete(cur) || cur.Length >= Limits.MaxDigits)
        {
            // 이미 완성된 칸(마지막 칸)에 더 누르면 무시
            return;
        }

        cur += (char)('0' + digit);
        _values[Active] = cur;

        if (IsComplete(cur) && Active != BpField.Pulse)
            Active = Active + 1;
    }

    /// <summary>지우기: 현재 칸이 비어 있으면 앞 칸으로 가서 한 자리 지운다.</summary>
    public void Backspace()
    {
        _replaceOnNextDigit = false;
        if (_values[Active].Length == 0 && Active != BpField.Systolic)
            Active = Active - 1;

        var cur = _values[Active];
        if (cur.Length > 0) _values[Active] = cur[..^1];
    }

    public void Select(BpField field)
    {
        Active = field;
        _replaceOnNextDigit = _values[field].Length > 0;
    }

    private bool _replaceOnNextDigit;

    public void Clear()
    {
        foreach (var k in _values.Keys.ToList()) _values[k] = "";
        _replaceOnNextDigit = false;
        Active = BpField.Systolic;
    }

    public void Load(int systolic, int diastolic, int? pulse)
    {
        _values[BpField.Systolic] = systolic.ToString();
        _values[BpField.Diastolic] = diastolic.ToString();
        _values[BpField.Pulse] = pulse?.ToString() ?? "";
        Active = BpField.Systolic;
    }

    public int? SystolicValue => Parse(Systolic);
    public int? DiastolicValue => Parse(Diastolic);
    public int? PulseValue => Parse(Pulse);

    private static int? Parse(string s) => int.TryParse(s, out var v) ? v : null;

    /// <summary>칸별 한 줄 안내 (없으면 null). 입력 중인 미완성 값은 안내하지 않는다.</summary>
    public string? ErrorFor(BpField field)
    {
        switch (field)
        {
            case BpField.Systolic when SystolicValue is { } s && IsComplete(Systolic) && s is < Limits.SystolicMin or > Limits.SystolicMax:
                return $"수축기는 {Limits.SystolicMin}~{Limits.SystolicMax} 사이로 입력해 주세요.";
            case BpField.Diastolic when DiastolicValue is { } d && IsComplete(Diastolic) && d is < Limits.DiastolicMin or > Limits.DiastolicMax:
                return $"이완기는 {Limits.DiastolicMin}~{Limits.DiastolicMax} 사이로 입력해 주세요.";
            case BpField.Diastolic when SystolicValue is { } s2 && DiastolicValue is { } d2 && IsComplete(Diastolic) && s2 <= d2:
                return "수축기가 이완기보다 커야 합니다.";
            case BpField.Pulse when PulseValue is { } p && IsComplete(Pulse) && p is < Limits.PulseMin or > Limits.PulseMax:
                return $"심박수는 {Limits.PulseMin}~{Limits.PulseMax} 사이로 입력해 주세요.";
            default:
                return null;
        }
    }

    /// <summary>저장 가능 여부: 수축기·이완기 필수, 심박수는 비었거나 유효.</summary>
    public bool CanSave =>
        SystolicValue is { } s && DiastolicValue is { } d
        && s is >= Limits.SystolicMin and <= Limits.SystolicMax
        && d is >= Limits.DiastolicMin and <= Limits.DiastolicMax
        && s > d
        && (Pulse.Length == 0 || PulseValue is >= Limits.PulseMin and <= Limits.PulseMax);

    /// <summary>범위 안이지만 비정상적으로 높거나 낮아 확인이 필요한 값인가.</summary>
    public bool NeedsConfirmation =>
        CanSave && (SystolicValue >= ConfirmThresholds.SystolicAtOrAbove
                    || SystolicValue < ConfirmThresholds.SystolicBelow
                    || DiastolicValue >= ConfirmThresholds.DiastolicAtOrAbove
                    || PulseValue >= ConfirmThresholds.PulseAtOrAbove
                    || PulseValue < ConfirmThresholds.PulseBelow);
}

/// <summary>혈당 입력 칸 (1칸, 자동 이동 없음: 25 와 250 을 구분할 수 없으므로)</summary>
public sealed class GlucoseInputModel
{
    public string Value { get; private set; } = "";

    public void PressDigit(int digit)
    {
        if (digit is < 0 or > 9) throw new ArgumentOutOfRangeException(nameof(digit));
        if (Value.Length == 0 && digit == 0) return;
        if (Value.Length >= Limits.MaxDigits) return;
        Value += (char)('0' + digit);
    }

    public void Backspace()
    {
        if (Value.Length > 0) Value = Value[..^1];
    }

    public void Clear() => Value = "";

    public int? GlucoseValue => int.TryParse(Value, out var v) ? v : null;

    public bool CanSave => GlucoseValue is >= Limits.GlucoseMin and <= Limits.GlucoseMax;

    public string? Error =>
        Value.Length == Limits.MaxDigits && !CanSave ? $"혈당은 {Limits.GlucoseMin}~{Limits.GlucoseMax} 사이로 입력해 주세요." : null;

    public bool NeedsConfirmation =>
        CanSave && (GlucoseValue >= ConfirmThresholds.GlucoseAtOrAbove || GlucoseValue < ConfirmThresholds.GlucoseBelow);
}
