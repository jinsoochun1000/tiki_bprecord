using BpRecord.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace BpRecord.Components.Layout;

public partial class NavMenu
{
    private sealed record MenuItem(string Href, string Title, string Icon, NavLinkMatch Match = NavLinkMatch.Prefix);

    private static readonly MenuItem[] Items =
    [
        new("", "입력", Icons.Material.Filled.EditNote, NavLinkMatch.All),
        new("list", "기록", Icons.Material.Filled.ListAlt),
        new("stats", "통계", Icons.Material.Filled.BarChart),
        new("report", "진료용 보기", Icons.Material.Filled.LocalHospital),
        new("settings", "설정", Icons.Material.Filled.Settings),
    ];

    [Parameter] public bool IsOpen { get; set; }

    [Parameter] public EventCallback<bool> IsOpenChanged { get; set; }

    private Task CloseAsync() => IsOpen ? IsOpenChanged.InvokeAsync(false) : Task.CompletedTask;
}
