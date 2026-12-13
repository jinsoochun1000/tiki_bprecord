namespace tikibprecord.Core.Application.Records;

public sealed record DateGroup<T>(DateTime Date, IReadOnlyList<T> Items);

public static class RecordGrouping
{
    /// <summary>날짜별로 묶는다. 날짜는 최신순, 같은 날 안의 순서는 입력 순서를 유지한다.</summary>
    public static IReadOnlyList<DateGroup<T>> ByDate<T>(IEnumerable<T> items, Func<T, DateTime> dateOf) =>
        items.GroupBy(x => dateOf(x).Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new DateGroup<T>(g.Key, g.ToList()))
            .ToList();
}
