using Microsoft.AspNetCore.Components;

namespace tikibprecord.Components.Shared;

/// <summary>시스템 키보드 대신 쓰는 숫자 키패드 (키 높이 64px)</summary>
public partial class NumPad
{
    private static readonly int[] Digits = [1, 2, 3, 4, 5, 6, 7, 8, 9];

    [Parameter]
    public EventCallback<int> OnDigit { get; set; }

    [Parameter]
    public EventCallback OnBackspace { get; set; }

    [Parameter]
    public EventCallback OnNext { get; set; }

    /// <summary>칸이 하나뿐인 입력(혈당)에서는 "다음" 키를 숨긴다.</summary>
    [Parameter]
    public bool ShowNext { get; set; } = true;
}
