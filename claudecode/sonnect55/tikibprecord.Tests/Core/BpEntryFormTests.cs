using tikibprecord.Core.Application.Input;

namespace tikibprecord.Tests.Core;

public class BpEntryFormTests
{
    private static BpEntryForm Type(params int[] digits)
    {
        var form = new BpEntryForm();
        foreach (var d in digits)
        {
            form.PressDigit(d);
        }
        return form;
    }

    [Fact]
    public void ThreeDigitSystolic_StartingWith1_MovesToDiastolic()
    {
        var form = Type(1, 3);
        Assert.Equal(BpField.Systolic, form.ActiveField);

        form.PressDigit(2);

        Assert.Equal(132, form.Systolic);
        Assert.Equal(BpField.Diastolic, form.ActiveField);
    }

    [Fact]
    public void TwoDigitDiastolic_StartingWith8_MovesToPulse()
    {
        var form = Type(1, 3, 2, 8, 5);

        Assert.Equal(85, form.Diastolic);
        Assert.Equal(BpField.Pulse, form.ActiveField);
    }

    [Theory]
    [InlineData(2, 3)]
    [InlineData(1, 3)]
    [InlineData(3, 2)]
    [InlineData(5, 2)]
    [InlineData(9, 2)]
    public void RequiredDigits_DependsOnFirstDigit(int first, int expected)
    {
        Assert.Equal(expected, BpEntryForm.RequiredDigits((char)('0' + first)));
    }

    [Fact]
    public void FullSequence_FillsAllThreeFields_AndStaysOnPulse()
    {
        var form = Type(1, 3, 2, 8, 5, 7, 2);

        Assert.Equal((132, 85, 72), (form.Systolic!.Value, form.Diastolic!.Value, form.Pulse!.Value));
        Assert.Equal(BpField.Pulse, form.ActiveField);
        Assert.True(form.CanSave);
    }

    [Fact]
    public void ExtraDigits_AfterLastFieldComplete_AreIgnored()
    {
        var form = Type(1, 3, 2, 8, 5, 7, 2, 9);

        Assert.Equal(72, form.Pulse);
    }

    [Fact]
    public void LeadingZero_IsIgnored()
    {
        var form = Type(0, 9, 0);

        Assert.Equal(90, form.Systolic);
        Assert.Equal(BpField.Diastolic, form.ActiveField);
    }

    [Fact]
    public void ZeroInsideNumber_IsAccepted()
    {
        var form = Type(1, 0, 0, 6, 0);

        Assert.Equal(100, form.Systolic);
        Assert.Equal(60, form.Diastolic);
    }

    [Fact]
    public void Backspace_RemovesLastDigit()
    {
        var form = Type(1, 3);
        form.Backspace();

        Assert.Equal("1", form.GetDigits(BpField.Systolic));
        Assert.Equal(BpField.Systolic, form.ActiveField);
    }

    [Fact]
    public void Backspace_OnEmptyField_GoesBackToPreviousField()
    {
        var form = Type(1, 3, 2);
        Assert.Equal(BpField.Diastolic, form.ActiveField);

        form.Backspace();

        Assert.Equal(BpField.Systolic, form.ActiveField);
        Assert.Equal("13", form.GetDigits(BpField.Systolic));

        form.PressDigit(5);
        Assert.Equal(135, form.Systolic);
        Assert.Equal(BpField.Diastolic, form.ActiveField);
    }

    [Fact]
    public void Select_FilledField_NextDigitReplacesValue()
    {
        var form = Type(1, 3, 2, 8, 5);
        form.Select(BpField.Systolic);

        form.PressDigit(1);
        form.PressDigit(4);
        form.PressDigit(5);

        Assert.Equal(145, form.Systolic);
        Assert.Equal(85, form.Diastolic);
        Assert.Equal(BpField.Diastolic, form.ActiveField);
    }

    [Fact]
    public void Select_ThenZero_KeepsExistingValue()
    {
        var form = Type(1, 3, 2);
        form.Select(BpField.Systolic);

        form.PressDigit(0);

        Assert.Equal(132, form.Systolic);
    }

    [Fact]
    public void PulseIsOptional()
    {
        var form = Type(1, 2, 0, 8, 0);

        Assert.Null(form.Pulse);
        Assert.True(form.CanSave);
    }

    [Fact]
    public void SystolicNotGreaterThanDiastolic_CannotSave_WithMessage()
    {
        var form = Type(8, 0, 8, 5);

        Assert.False(form.CanSave);
        Assert.Equal("이완기는 수축기보다 낮아야 합니다.", form.GetError(BpField.Diastolic));
    }

    [Fact]
    public void OutOfRange_CannotSave_WithMessage()
    {
        var form = Type(2, 9, 0, 8, 0);   // 수축기 290

        Assert.False(form.CanSave);
        Assert.Equal("수축기는 50~260 사이로 입력해 주세요.", form.GetError(BpField.Systolic));
    }

    [Fact]
    public void IncompleteActiveField_ShowsNoErrorYet()
    {
        var form = Type(1);

        Assert.Null(form.GetError(BpField.Systolic));
        Assert.False(form.CanSave);
    }

    [Fact]
    public void LeftIncompleteField_ShowsError()
    {
        var form = Type(1, 5);           // 15 입력 중
        form.Select(BpField.Diastolic);

        Assert.Equal("수축기는 50~260 사이로 입력해 주세요.", form.GetError(BpField.Systolic));
    }

    [Fact]
    public void PulseOutOfRange_CannotSave()
    {
        var form = Type(1, 2, 0, 8, 0, 2, 5, 0);   // 심박수 250

        Assert.False(form.CanSave);
        Assert.NotNull(form.GetError(BpField.Pulse));
    }

    [Theory]
    [InlineData(new[] { 1, 8, 0, 9, 0 }, true)]    // 180/90
    [InlineData(new[] { 1, 7, 9, 9, 0 }, false)]   // 179/90
    [InlineData(new[] { 1, 6, 0, 1, 1, 0 }, true)] // 160/110
    public void NeedsConfirmation_ForVeryHighValues(int[] digits, bool expected)
    {
        Assert.Equal(expected, Type(digits).NeedsConfirmation);
    }

    [Fact]
    public void Clear_ResetsToSystolic()
    {
        var form = Type(1, 3, 2, 8, 5);
        form.Clear();

        Assert.True(form.IsEmpty);
        Assert.Equal(BpField.Systolic, form.ActiveField);
    }

    [Fact]
    public void Fill_RestoresValues_AndNextDigitReplaces()
    {
        var form = new BpEntryForm();
        form.Fill(132, 85, null);

        Assert.True(form.CanSave);
        form.PressDigit(1);
        form.PressDigit(2);
        form.PressDigit(8);

        Assert.Equal(128, form.Systolic);
    }
}
