namespace tikibprecord.Core.Application.Interfaces;

/// <summary>앱 시작 시 DB 파일 생성과 스키마 마이그레이션을 수행한다.</summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken ct = default);
}
