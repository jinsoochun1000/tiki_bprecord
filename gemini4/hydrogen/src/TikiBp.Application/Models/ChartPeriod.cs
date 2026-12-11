namespace TikiBp.Application.Models;

public enum ChartPeriod
{
    OneWeek = 7,
    OneMonth = 30,
    ThreeMonths = 90
}

public static class ChartPeriodExtensions
{
    public static string ToKoreanLabel(this ChartPeriod period) => period switch
    {
        ChartPeriod.OneWeek => "1주일",
        ChartPeriod.OneMonth => "1개월",
        ChartPeriod.ThreeMonths => "3개월",
        _ => "1개월"
    };
}
