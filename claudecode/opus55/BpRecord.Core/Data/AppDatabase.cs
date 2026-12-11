using System.Reflection;
using System.Text.RegularExpressions;
using SQLite;
using SQLitePCL;

namespace BpRecord.Core.Data;

/// <summary>
/// SQLite 연결 생성, DDL 스크립트 실행, PRAGMA user_version 마이그레이션 (Rules §3, §4.1).
/// 테이블은 ORM CreateTable 이 아니라 EmbeddedResource SQL 스크립트로 만든다.
/// </summary>
public sealed partial class AppDatabase : IAsyncDisposable
{
    private const string ScriptPrefix = "BpRecord.Core.Scripts.";

    private readonly string _path;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    public AppDatabase(string path) => _path = path;

    public string DatabasePath => _path;

    /// <summary>앱이 아는 최신 스키마 버전 (포함된 스크립트 중 가장 큰 번호)</summary>
    public static int LatestSchemaVersion => LoadScripts().Max(s => s.Version);

    /// <summary>초기화(마이그레이션 포함)가 끝난 연결을 돌려준다.</summary>
    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_connection is not null) return _connection;

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection is not null) return _connection;

            var conn = new SQLiteAsyncConnection(_path,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex,
                storeDateTimeAsTicks: false);
            await MigrateAsync(conn).ConfigureAwait(false);
            _connection = conn;
            return conn;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<int> GetSchemaVersionAsync()
    {
        var conn = await GetConnectionAsync().ConfigureAwait(false);
        return await conn.ExecuteScalarAsync<int>("PRAGMA user_version").ConfigureAwait(false);
    }

    private static async Task MigrateAsync(SQLiteAsyncConnection conn)
    {
        var current = await conn.ExecuteScalarAsync<int>("PRAGMA user_version").ConfigureAwait(false);
        foreach (var script in LoadScripts().Where(s => s.Version > current).OrderBy(s => s.Version))
        {
            await conn.RunInTransactionAsync(c =>
            {
                ExecScript(c, script.Sql);
                // 스크립트 안의 PRAGMA 와 무관하게 실행기가 버전을 확정한다 (같은 트랜잭션).
                c.Execute($"PRAGMA user_version = {script.Version}");
            }).ConfigureAwait(false);
        }
    }

    /// <summary>여러 문장으로 된 스크립트를 sqlite3_exec 로 실행 (주석·트리거 안전).</summary>
    internal static void ExecScript(SQLiteConnection conn, string sql)
    {
        var rc = raw.sqlite3_exec(conn.Handle, sql, out var errMsg);
        if (rc != raw.SQLITE_OK)
            throw SQLiteException.New((SQLite3.Result)rc, errMsg ?? "migration failed");
    }

    internal sealed record Script(int Version, string Name, string Sql);

    internal static IReadOnlyList<Script> LoadScripts()
    {
        var asm = typeof(AppDatabase).Assembly;
        var list = new List<Script>();
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith(ScriptPrefix, StringComparison.Ordinal)))
        {
            var file = name[ScriptPrefix.Length..];
            var m = ScriptNameRegex().Match(file);
            if (!m.Success) continue;
            using var stream = asm.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            list.Add(new Script(int.Parse(m.Groups[1].Value), file, reader.ReadToEnd()));
        }
        if (list.Count == 0) throw new InvalidOperationException("No migration scripts embedded.");
        return list;
    }

    [GeneratedRegex(@"^(\d{3})_.+\.sql$")]
    private static partial Regex ScriptNameRegex();

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync().ConfigureAwait(false);
            _connection = null;
        }
    }
}
