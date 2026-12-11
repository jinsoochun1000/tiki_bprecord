using BpRecord.Core.Common;
using BpRecord.Core.Data;
using BpRecord.Core.Models;
using SQLite;

namespace BpRecord.Core.Repositories;

public interface IBpRepository
{
    Task<long> InsertAsync(BpReading reading);
    Task UpdateAsync(BpReading reading);
    /// <summary>물리 삭제. 실행취소용으로 삭제된 행을 돌려준다.</summary>
    Task<BpReading?> DeleteAsync(long id);
    /// <summary>실행취소: 같은 ID·생성일시로 다시 넣는다.</summary>
    Task RestoreAsync(BpReading reading);
    Task<BpReading?> GetAsync(long id);
    Task<BpReading?> GetLatestAsync();
    /// <summary>MEASURED_AT 이 [from, to) 인 기록, 최신순. null 이면 제한 없음.</summary>
    Task<List<BpReading>> GetRangeAsync(DateTime? from, DateTime? to);
    Task<int> CountAsync();
    Task<int> CountCreatedAfterAsync(string createdAfter);
    Task<string?> GetOldestCreatedAtAsync();
}

public sealed class BpRepository(AppDatabase db) : IBpRepository
{
    internal const string SelectColumns =
        "ID, MEASURED_AT, SYSTOLIC, DIASTOLIC, PULSE, ARM, TIME_TAG, MEMO, CREATED_AT, UPDATED_AT";

    public async Task<long> InsertAsync(BpReading r)
    {
        var conn = await db.GetConnectionAsync();
        long id = 0;
        await conn.RunInTransactionAsync(c => id = Insert(c, r, keepIdentity: false));
        r.Id = id;
        return id;
    }

    /// <summary>트랜잭션 안에서 호출하는 동기 삽입 (Import 에서 재사용).</summary>
    internal static long Insert(SQLiteConnection c, BpReading r, bool keepIdentity, bool preserveTimestamps = false)
    {
        var now = DbTime.ToDb(DateTime.Now);
        var created = preserveTimestamps && !string.IsNullOrEmpty(r.CreatedAt) ? r.CreatedAt : now;
        var updated = preserveTimestamps && !string.IsNullOrEmpty(r.UpdatedAt) ? r.UpdatedAt : now;
        if (keepIdentity)
        {
            c.Execute(
                "INSERT INTO BP_RECORD (ID, MEASURED_AT, SYSTOLIC, DIASTOLIC, PULSE, ARM, TIME_TAG, MEMO, CREATED_AT, UPDATED_AT) " +
                "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
                r.Id, r.MeasuredAt, r.Systolic, r.Diastolic, r.Pulse, r.Arm, r.TimeTag, r.Memo,
                string.IsNullOrEmpty(r.CreatedAt) ? now : r.CreatedAt,
                string.IsNullOrEmpty(r.UpdatedAt) ? now : r.UpdatedAt);
            return r.Id;
        }

        c.Execute(
            "INSERT INTO BP_RECORD (MEASURED_AT, SYSTOLIC, DIASTOLIC, PULSE, ARM, TIME_TAG, MEMO, CREATED_AT, UPDATED_AT) " +
            "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)",
            r.MeasuredAt, r.Systolic, r.Diastolic, r.Pulse, r.Arm, r.TimeTag, r.Memo, created, updated);
        r.CreatedAt = created;
        r.UpdatedAt = updated;
        return c.ExecuteScalar<long>("SELECT last_insert_rowid()");
    }

    public async Task UpdateAsync(BpReading r)
    {
        var conn = await db.GetConnectionAsync();
        r.UpdatedAt = DbTime.ToDb(DateTime.Now);
        var n = await conn.ExecuteAsync(
            "UPDATE BP_RECORD SET MEASURED_AT = ?, SYSTOLIC = ?, DIASTOLIC = ?, PULSE = ?, ARM = ?, TIME_TAG = ?, MEMO = ?, UPDATED_AT = ? " +
            "WHERE ID = ?",
            r.MeasuredAt, r.Systolic, r.Diastolic, r.Pulse, r.Arm, r.TimeTag, r.Memo, r.UpdatedAt, r.Id);
        if (n != 1) throw new UserFacingException("수정할 기록을 찾지 못했습니다.");
    }

    public async Task<BpReading?> DeleteAsync(long id)
    {
        var conn = await db.GetConnectionAsync();
        BpReading? deleted = null;
        await conn.RunInTransactionAsync(c =>
        {
            deleted = c.Query<BpReading>($"SELECT {SelectColumns} FROM BP_RECORD WHERE ID = ?", id).FirstOrDefault();
            if (deleted is not null) c.Execute("DELETE FROM BP_RECORD WHERE ID = ?", id);
        });
        return deleted;
    }

    public async Task RestoreAsync(BpReading r)
    {
        var conn = await db.GetConnectionAsync();
        await conn.RunInTransactionAsync(c => Insert(c, r, keepIdentity: true));
    }

    public async Task<BpReading?> GetAsync(long id)
    {
        var conn = await db.GetConnectionAsync();
        var list = await conn.QueryAsync<BpReading>($"SELECT {SelectColumns} FROM BP_RECORD WHERE ID = ?", id);
        return list.FirstOrDefault();
    }

    public async Task<BpReading?> GetLatestAsync()
    {
        var conn = await db.GetConnectionAsync();
        var list = await conn.QueryAsync<BpReading>(
            $"SELECT {SelectColumns} FROM BP_RECORD ORDER BY MEASURED_AT DESC, ID DESC LIMIT 1");
        return list.FirstOrDefault();
    }

    public async Task<List<BpReading>> GetRangeAsync(DateTime? from, DateTime? to)
    {
        var conn = await db.GetConnectionAsync();
        return await conn.QueryAsync<BpReading>(
            $"SELECT {SelectColumns} FROM BP_RECORD WHERE MEASURED_AT >= ? AND MEASURED_AT < ? " +
            "ORDER BY MEASURED_AT DESC, ID DESC",
            from is null ? "0000" : DbTime.ToDb(from.Value),
            to is null ? "9999" : DbTime.ToDb(to.Value));
    }

    public async Task<int> CountAsync()
    {
        var conn = await db.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM BP_RECORD");
    }

    public async Task<int> CountCreatedAfterAsync(string createdAfter)
    {
        var conn = await db.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM BP_RECORD WHERE CREATED_AT > ?", createdAfter);
    }

    public async Task<string?> GetOldestCreatedAtAsync()
    {
        var conn = await db.GetConnectionAsync();
        return await conn.ExecuteScalarAsync<string?>("SELECT MIN(CREATED_AT) FROM BP_RECORD");
    }
}
