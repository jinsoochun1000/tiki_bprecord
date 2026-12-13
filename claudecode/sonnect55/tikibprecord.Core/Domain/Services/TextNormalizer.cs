namespace tikibprecord.Core.Domain.Services;

public static class TextNormalizer
{
    /// <summary>앞뒤 공백을 지우고, 빈 문자열은 null 로 바꾼다.</summary>
    public static string? Normalize(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
