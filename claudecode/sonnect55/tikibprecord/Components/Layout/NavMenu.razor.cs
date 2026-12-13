using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace tikibprecord.Components.Layout;

public partial class NavMenu
{
    /// <summary>햄버거 메뉴 항목 (새 화면을 만들면 여기에 연결한다: rules.md §6)</summary>
    private static readonly NavGroup[] Groups =
    [
        new("기록하기",
        [
            new("/", Icons.Material.Filled.EditNote, "혈압 · 혈당 입력"),
            new("/records", Icons.Material.Filled.ReceiptLong, "기록"),
            new("/stats", Icons.Material.Filled.ShowChart, "통계"),
            new("/clinic", Icons.Material.Filled.MedicalInformation, "진료용 보기"),
        ]),
        new("데이터 지키기",
        [
            new("/backup", Icons.Material.Filled.Backup, "백업 · 복원"),
            new("/settings", Icons.Material.Filled.Settings, "설정"),
        ]),
    ];

    /// <summary>메뉴 셀을 누르거나 닫기 아이콘을 누르면 드로어를 닫는다.</summary>
    [Parameter]
    public EventCallback OnCloseDrawer { get; set; }

    private sealed record NavItem(string Href, string Icon, string Title);

    private sealed record NavGroup(string Label, NavItem[] Items);
}
