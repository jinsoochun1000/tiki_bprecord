using BpRecord.Core.Data;
using SQLite;

namespace BpRecord.Core.Repositories;

public interface ISettingsRepository
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string? value);
    Task<Dictionary<string, string?>> GetAllAsync();
}

public sealed class SettingsRepository(AppDatabase db) : ISettingsRepository
{
    private sealed class Row
    {
        [Column("SETTING_KEY")] public string Key { get; set; } = "";
        [Column("SETTING_VALUE")] public string? Value { get; set; }
    }

    public async Task<string?> GetAsync(string key)
    {
        var conn = await db.GetConnectionAsync();
        var rows = await conn.QueryAsync<Row>("SELECT SETTING_KEY, SETTING_VALUE FROM APP_SETTING WHERE SETTING_KEY = ?", key);
        return rows.FirstOrDefault()?.Value;
    }

    public async Task SetAsync(string key, string? value)
    {
        var conn = await db.GetConnectionAsync();
        await conn.ExecuteAsync(
            "INSERT INTO APP_SETTING (SETTING_KEY, SETTING_VALUE) VALUES (?, ?) " +
            "ON CONFLICT(SETTING_KEY) DO UPDATE SET SETTING_VALUE = excluded.SETTING_VALUE",
            key, value);
    }

    internal static void Set(SQLiteConnection c, string key, string? value) =>
        c.Execute(
            "INSERT INTO APP_SETTING (SETTING_KEY, SETTING_VALUE) VALUES (?, ?) " +
            "ON CONFLICT(SETTING_KEY) DO UPDATE SET SETTING_VALUE = excluded.SETTING_VALUE",
            key, value);

    public async Task<Dictionary<string, string?>> GetAllAsync()
    {
        var conn = await db.GetConnectionAsync();
        var rows = await conn.QueryAsync<Row>("SELECT SETTING_KEY, SETTING_VALUE FROM APP_SETTING ORDER BY SETTING_KEY");
        return rows.ToDictionary(r => r.Key, r => r.Value);
    }
}
