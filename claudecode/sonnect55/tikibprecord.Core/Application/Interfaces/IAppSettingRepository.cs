namespace tikibprecord.Core.Application.Interfaces;

public interface IAppSettingRepository
{
    /// <summary>값이 없거나 키가 없으면 null.</summary>
    Task<string?> GetAsync(string key, CancellationToken ct = default);

    Task<IReadOnlyDictionary<string, string?>> GetAllAsync(CancellationToken ct = default);

    /// <summary>키가 없으면 추가, 있으면 수정.</summary>
    Task SetAsync(string key, string? value, CancellationToken ct = default);
}
