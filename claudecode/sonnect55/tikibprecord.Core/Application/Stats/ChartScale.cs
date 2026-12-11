using tikibprecord.Core.Domain.Constants;

namespace tikibprecord.Core.Application.Stats;

/// <summary>혈압 추이 차트의 세로축 범위와 눈금 (순수 계산)</summary>
public static class ChartScale
{
    public const int TickStep = 20;

    /// <summary>차트에 항상 보이는 기준선: 수축기 140, 이완기 90 (고혈압 1기 시작값)</summary>
    public static int SystolicGuide => BpStageCriteria.SystolicStage1;

    public static int DiastolicGuide => BpStageCriteria.DiastolicStage1;

    /// <summary>
    /// 값과 기준선(90, 140)이 모두 들어가도록 20 단위로 넓힌 [Min, Max].
    /// 값이 없으면 기준선만 들어가는 80 ~ 160.
    /// </summary>
    public static (int Min, int Max) YDomain(IEnumerable<double> values)
    {
        var list = values.ToList();
        var low = Math.Min(list.Count == 0 ? DiastolicGuide : list.Min(), DiastolicGuide);
        var high = Math.Max(list.Count == 0 ? SystolicGuide : list.Max(), SystolicGuide);

        // 기준선이 축 끝에 붙지 않게 한 칸 여유를 둔다
        var min = (int)Math.Floor((low - 10) / TickStep) * TickStep;
        var max = (int)Math.Ceiling((high + 10) / TickStep) * TickStep;
        return (Math.Max(0, min), max);
    }

    public static IReadOnlyList<int> YTicks(int min, int max)
    {
        var ticks = new List<int>();
        for (var v = min; v <= max; v += TickStep)
        {
            ticks.Add(v);
        }
        return ticks;
    }

    /// <summary>
    /// 가로축에 날짜 글자를 붙일 점의 위치. 처음과 마지막은 항상 넣고, 그 사이는 고르게 최대 <paramref name="maxLabels"/>개.
    /// </summary>
    public static IReadOnlyList<int> XLabelIndexes(int count, int maxLabels = 4)
    {
        if (count <= 0)
        {
            return [];
        }
        if (count <= maxLabels)
        {
            return Enumerable.Range(0, count).ToList();
        }

        return Enumerable.Range(0, maxLabels)
            .Select(i => (int)Math.Round(i * (count - 1) / (double)(maxLabels - 1)))
            .Distinct()
            .ToList();
    }
}
