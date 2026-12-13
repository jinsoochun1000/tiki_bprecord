namespace tikibprecord.Infrastructure.Persistence.Configurations;

internal static class SqlFragments
{
    /// <summary>현재 로컬 시각 기본값 (EF 를 거치지 않는 INSERT 대비)</summary>
    public const string LocalNow = "strftime('%Y-%m-%d %H:%M:%S','now','localtime')";

    /// <summary>'yyyy-MM-dd HH:mm:ss' 형식이며 실제로 존재하는 일시인지 검사</summary>
    public static string ValidDateTime(string column) =>
        $"length({column}) = 19 AND datetime({column}) = {column}";
}
