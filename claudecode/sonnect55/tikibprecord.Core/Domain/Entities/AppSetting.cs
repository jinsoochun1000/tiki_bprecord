namespace tikibprecord.Core.Domain.Entities;

/// <summary>앱 설정 Key-Value (TB_APP_SETTING)</summary>
public class AppSetting
{
    public string Key { get; set; } = string.Empty;

    public string? Value { get; set; }
}
