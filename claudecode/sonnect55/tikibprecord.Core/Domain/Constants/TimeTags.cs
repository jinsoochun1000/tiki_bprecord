namespace tikibprecord.Core.Domain.Constants;

/// <summary>측정 시간대 태그 기본 목록 (TIME_TAG 에 그대로 저장)</summary>
public static class TimeTags
{
    public static IReadOnlyList<string> All { get; } = ["아침", "저녁", "복약 전", "복약 후", "운동 후"];
}
