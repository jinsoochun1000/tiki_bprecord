using BpRecord.Core.Common;
using BpRecord.Core.Data;
using BpRecord.Core.Models;
using SQLite;

namespace BpRecord.Core.Repositories;

public interface IGlucoseRepository
{
    Task<long> InsertAsync(GlucoseReading reading);
    Task UpdateAsync(GlucoseReading reading);
    Task<GlucoseReading?> DeleteAsync(long id);
    Task RestoreAsync(GlucoseReading reading);
    Task<GlucoseReading?> GetAsync(long id);
    Task<GlucoseReading?> GetLatestAsync();
    Task<List<GlucoseReading>> GetRangeAsync(DateTime? from, DateTime? to);
    Task<int> CountAsync();
    Task<int> CountCreatedAfterAsync(string createdAfter);
    Task<string?> GetOldestCreatedAtAsync();
}

public sealed class GlucoseRepository(AppDatabase db) : IGlucoseRepository
{
    internal const string SelectColumns = "ID, MEASURED_AT, GLUCOSE, TIMING, MEMO, CREATED_AT, UPDATED_AT";

    public async Task<long> InsertAsync(GlucoseReading r)
    {
        var conn = await db.GetConnectionAsync();
        long id = 0;
        await conn.RunInTransactionAsync(c => id = Insert(c, r, keepIdentity: false));
        r.Id = id;
        return id;
    }

    internal static long Insert(SQLiteConnection c, GlucoseReading r, bool keepIdentity, bool preserveTimestamps = false)
    {
        var now = DbTime.ToDb(DateTime.Now);
        var created = preserveTimestamps && !string.IsNullOrEmpty(r.CreatedAt) ? r.CreatedAt : now;
        var updated = preserveTimestamps && !string.IsNullOrEmpty(r.UpdatedAt) ? r.UpdatedAt : now;
        if (keepIdentity)
        {
            c.Execute(
                "INSERT INTO GLUCOSE_RECORD (ID, MEASURED_AT, GLUCOSE, TIMING, MEMO, CREATED_AT, UPDATED_AT) VALUES (?, ?, ?, ?, ?, ?, ?)",
                r.Id, r.MeasuredAt, r.Glucose, r.Timing, r.Memo,
                string.IsNullOrEmpty(r.CreatedAt) ? now : r.CreatedAt,
                string.IsNullOrEmpty(r.UpdatedAt) ? now : r.UpdatedAt);
            return r.Id;
        }

        c.Execute(
            "INSERT INTO GLUCOSE_RECORD (MEASURED_AT, GLUCOSE, TIMING, MEMO, CREATED_AT, UPDATED_AT) VALUES (?, ?, ?, ?, ?, ?)",
            r.MeasuredAt, r.Glucose, r.Timing, r.Memo, created, updated);
        r.CreatedAt = created;
        r.UpdatedAt = updated;
        return c.ExecuteScalar<long>("SELECT last_insert_rowid()");
    }

    public async Task UpdateAsync(GlucoseReading r)
    {
        var conn = await db.GetConnectionAsync();
        r.UpdatedAt = DbTime.ToDb(DateTime.Now);
        var n = await conn.ExecuteAsync(
            "UPDATE GLUCOSE_RECORD SET MEASURED_AT = ?, GLUCOSE = ?, TIMING = ?, MEMO = ?, UPDATED_AT = ? WHERE ID = ?",
            r.MeasuredAt, r.Glucose, r.Timing, r.Memo, r.UpdatedAt, r.Id);
        if (n != 1) throw new UserFacingException("수정할 기록을 찾지 못했습니다.");
    }

    public async Task<GlucoseReading?> DeleteAsync(long id)
    {
        var conn = await db.GetConnectionAsync();
        GlucoseReading? deleted = null;
        await conn.RunInTransactionAsync(c =>
        {
            deleted = c.Query<GlucoseReading>($"SELECT {SelectColumns} FROM GLUCOSE_RECORD WHERE ID = ?", id).FirstOrDefault();
            if (deleted is not null) c.Execute("DELETE FROM GLUCOSE_RECORD WHERE ID = ?", id);
        });
        return deleted;
    }

    public async Task RestoreAsync(GlucoseReading r)
    {
        var conn = await db.GetConnectionAsync();
        await conn.RunInTransactionAsync(c => Insert(c, r, keepIdentity: true));
    }

    public async Task<GlucoseReading?> GetAsync(long id)
    {
        var conn = await db.GetConnectionAsync();
        var list = await conn.QueryAsync<GlucoseReading>($"SELECT {SelectColumns} FROM GLUCOSE_RECORD WHERE ID = ?", id);
        return list.FirstOrDefault();
    }

    public async Task<GlucoseReading?> GetLatestAsync()
    {
        var conn = await db.GetConnectionAsync();
        var list = await conn.QueryAsync<GlucoseReading>(
            $"SELECT {SelectColumns} FROM GLUCOSE_RECORD ORDER BY MEASURED_AT DESC, ID DESC LIMIT 1");
        return list.FirstOrDefault();
    }

    public async Task<List<GlucoseReading>> GetRangeAsync(DateTime? from, DateTime? to)
    {
        var conn = await db.GetConnectionAsync();
        return await conn.QueryAsync<GlucoseReading>(
            $"SELECT {SelectColumns} FROM GLUCOSE_RECORD WHERE MEASURED_AT >= ? AND MEASURED_AT < ? " +
            "ORDER BY MEASURED_AT DESC, ID DESC",
            from is null ? "0000" : DbTime.ToDb(from.Value),
            to is null ? "9999" : DbTime.ToDb(to.Value));
    }

    public async Task<int> CountAsync()
    {
        var conn = await db.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM GLUCOSE_RECORD");
    }

    public async Task<int> CountCreatedAfterAsync(string createdAfter)
    {
        var conn = await db.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM GLUCOSE_RECORD WHERE CREATED_AT > ?", createdAfter);
    }

    public async Task<string?> GetOldestCreatedAtAsync()
    {
        var conn = await db.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<string?>("SELECT MIN(CREATED_AT) FROM GLUCOSE_RECORD");
    }
}
