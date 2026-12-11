using Microsoft.AspNetCore.Components;
using tikibprecord.Core.Application.Input;

namespace tikibprecord.Components.Shared;

/// <summary>수축기·이완기·심박수 칸 + 한 줄 오류 안내 + 숫자 키패드</summary>
public partial class BpEntryPad
{
    private static readonly BpField[] Fields = [BpField.Systolic, BpField.Diastolic, BpField.Pulse];

    [Parameter, EditorRequired]
    public BpEntryForm Form { get; set; } = default!;

    /// <summary>빈 칸에 회색으로 보여 줄 참고값 (수축기, 이완기, 심박수)</summary>
    [Parameter]
    public (int Systolic, int Diastolic, int? Pulse)? Placeholder { get; set; }

    /// <summary>입력이 바뀔 때마다 부모가 다시 그리도록 알린다 (저장 버튼 활성화 등).</summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    private string? FirstError => Fields.Select(Form.GetError).FirstOrDefault(e => e is not null);

    private Task RunAsync(Action action)
    {
        action();
        return OnChanged.InvokeAsync();
    }

    private string? PlaceholderOf(BpField field) => Placeholder is not { } p
        ? null
        : field switch
        {
            BpField.Systolic => p.Systolic.ToString(),
            BpField.Diastolic => p.Diastolic.ToString(),
            _ => p.Pulse?.ToString(),
        };

    private static string FieldCaption(BpField field) => field switch
    {
        BpField.Systolic => "수축기",
        BpField.Diastolic => "이완기",
        _ => "심박수 (선택)",
    };
}
