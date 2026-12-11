using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Services;

namespace tikibprecord.Core.Application.Input;

/// <summary>혈당 한 칸 키패드 입력 상태 (최대 3자리, mg/dL)</summary>
public sealed class GlucoseEntryForm
{
    public const int MaxDigits = 3;

    private bool _replaceOnNextDigit;

    public string Digits { get; private set; } = "";

    public int? Value => Digits.Length == 0 ? null : int.Parse(Digits);

    public bool CanSave => Value is { } v && GlucoseRules.IsInRange(v);

    public bool NeedsConfirmation => Value is { } v && GlucoseRules.NeedsConfirmation(v);

    /// <summary>
    /// 범위를 넘은 값만 알린다. 20 미만은 아직 입력 중일 수 있어(예: 12 → 120) 저장만 막고 알리지 않는다.
    /// </summary>
    public string? Error =>
        Value is { } v && (v > MeasurementLimits.GlucoseMax || (Digits.Length == MaxDigits && v < MeasurementLimits.GlucoseMin))
            ? $"혈당은 {MeasurementLimits.GlucoseMin}~{MeasurementLimits.GlucoseMax} mg/dL 사이로 입력해 주세요."
            : null;

    public void PressDigit(int digit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(digit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(digit, 9);

        if (digit == 0 && (Digits.Length == 0 || _replaceOnNextDigit))
        {
            return; // 첫 자리 0 무시 (덮어쓰기 대기 중에도 기존 값 유지)
        }
        if (_replaceOnNextDigit)
        {
            Digits = "";
            _replaceOnNextDigit = false;
        }
        if (Digits.Length < MaxDigits)
        {
            Digits += digit;
        }
    }

    public void Backspace()
    {
        _replaceOnNextDigit = false;
        if (Digits.Length > 0)
        {
            Digits = Digits[..^1];
        }
    }

    /// <summary>칸을 다시 누르면 다음 숫자가 기존 값을 대신한다.</summary>
    public void Select() => _replaceOnNextDigit = Digits.Length > 0;

    public void Clear()
    {
        Digits = "";
        _replaceOnNextDigit = false;
    }

    /// <summary>수정·실행취소용: 값을 채우고 다음 숫자는 덮어쓴다.</summary>
    public void Fill(int value)
    {
        Digits = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _replaceOnNextDigit = true;
    }
}
