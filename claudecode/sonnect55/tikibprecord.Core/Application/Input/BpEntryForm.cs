using tikibprecord.Core.Domain.Services;
using static tikibprecord.Core.Domain.Constants.MeasurementLimits;

namespace tikibprecord.Core.Application.Input;

/// <summary>
/// 혈압 숫자 입력 상태 (UI 독립). 키패드 입력, 자동 다음 칸 이동, 칸별 오류 문구를 담당한다.
/// <para>자동 이동 규칙: 첫 자리가 1·2 이면 3자리, 3~9 이면 2자리를 채우면 다음 칸으로 간다.</para>
/// </summary>
public sealed class BpEntryForm
{
    private readonly Dictionary<BpField, string> _digits = new()
    {
        [BpField.Systolic] = string.Empty,
        [BpField.Diastolic] = string.Empty,
        [BpField.Pulse] = string.Empty,
    };

    /// <summary>칸을 직접 눌러 고른 직후에는 다음 숫자가 기존 값을 대신한다.</summary>
    private bool _replaceOnNextDigit;

    public BpField ActiveField { get; private set; } = BpField.Systolic;

    public bool IsEmpty => _digits.Values.All(d => d.Length == 0);

    /// <summary>첫 자리 숫자로 정해지는 이 칸의 자릿수</summary>
    public static int RequiredDigits(char firstDigit) => firstDigit is '1' or '2' ? 3 : 2;

    public static bool IsComplete(string digits) =>
        digits.Length > 0 && digits.Length >= RequiredDigits(digits[0]);

    public string GetDigits(BpField field) => _digits[field];

    public int? GetValue(BpField field) =>
        _digits[field].Length == 0 ? null : int.Parse(_digits[field]);

    public int? Systolic => GetValue(BpField.Systolic);

    public int? Diastolic => GetValue(BpField.Diastolic);

    public int? Pulse => GetValue(BpField.Pulse);

    public void PressDigit(int digit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(digit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(digit, 9);

        var current = _digits[ActiveField];

        // 유효한 측정값은 0 으로 시작하지 않는다 (첫 자리 0 은 무시)
        if (digit == 0 && (current.Length == 0 || _replaceOnNextDigit))
        {
            return;
        }

        if (_replaceOnNextDigit)
        {
            current = string.Empty;
            _replaceOnNextDigit = false;
        }

        if (IsComplete(current))
        {
            return;
        }

        current += (char)('0' + digit);
        _digits[ActiveField] = current;

        if (IsComplete(current))
        {
            MoveNext();
        }
    }

    /// <summary>한 자리 지운다. 빈 칸에서 누르면 앞 칸으로 돌아가 그 칸의 마지막 자리를 지운다.</summary>
    public void Backspace()
    {
        _replaceOnNextDigit = false;

        if (_digits[ActiveField].Length == 0 && ActiveField != BpField.Systolic)
        {
            ActiveField -= 1;
        }

        var current = _digits[ActiveField];
        if (current.Length > 0)
        {
            _digits[ActiveField] = current[..^1];
        }
    }

    /// <summary>칸을 직접 눌러 이동한다.</summary>
    public void Select(BpField field)
    {
        ActiveField = field;
        _replaceOnNextDigit = _digits[field].Length > 0;
    }

    /// <summary>다음 칸으로 이동한다. 마지막 칸이면 그대로 있다.</summary>
    public void MoveNext()
    {
        _replaceOnNextDigit = false;
        if (ActiveField != BpField.Pulse)
        {
            ActiveField += 1;
            _replaceOnNextDigit = _digits[ActiveField].Length > 0;
        }
    }

    public void Clear()
    {
        foreach (var key in _digits.Keys)
        {
            _digits[key] = string.Empty;
        }
        ActiveField = BpField.Systolic;
        _replaceOnNextDigit = false;
    }

    /// <summary>저장했던 값을 다시 채운다 (저장 실행취소 후 수정용).</summary>
    public void Fill(int systolic, int diastolic, int? pulse)
    {
        _digits[BpField.Systolic] = systolic.ToString();
        _digits[BpField.Diastolic] = diastolic.ToString();
        _digits[BpField.Pulse] = pulse?.ToString() ?? string.Empty;
        ActiveField = BpField.Systolic;
        _replaceOnNextDigit = true;
    }

    /// <summary>저장 가능 여부: 수축기·이완기 필수, 범위 안, 수축기 > 이완기, 심박수는 비었거나 범위 안</summary>
    public bool CanSave =>
        Systolic is { } s && Diastolic is { } d && BpValueRules.IsValid(s, d, Pulse);

    public bool NeedsConfirmation =>
        CanSave && BpValueRules.NeedsConfirmation(Systolic!.Value, Diastolic!.Value);

    /// <summary>
    /// 칸 아래 한 줄 안내. 입력 중인 칸은 자릿수를 다 채운 뒤에만 보여 준다.
    /// </summary>
    public string? GetError(BpField field)
    {
        if (GetValue(field) is not { } value)
        {
            return null;
        }
        if (field == ActiveField && !IsComplete(_digits[field]) && !_replaceOnNextDigit)
        {
            return null;
        }

        return field switch
        {
            BpField.Systolic when !BpValueRules.IsSystolicInRange(value) =>
                $"수축기는 {SystolicMin}~{SystolicMax} 사이로 입력해 주세요.",
            BpField.Diastolic when !BpValueRules.IsDiastolicInRange(value) =>
                $"이완기는 {DiastolicMin}~{DiastolicMax} 사이로 입력해 주세요.",
            BpField.Diastolic when Systolic is { } s && BpValueRules.IsSystolicInRange(s) && s <= value =>
                "이완기는 수축기보다 낮아야 합니다.",
            BpField.Pulse when !BpValueRules.IsPulseInRange(value) =>
                $"심박수는 {PulseMin}~{PulseMax} 사이로 입력해 주세요.",
            _ => null,
        };
    }
}
