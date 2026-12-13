using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using tikibprecord.Core.Application.Stats;

namespace tikibprecord.Components.Shared;

/// <summary>
/// 일별 평균 혈압 추이 (SVG, JS 차트 라이브러리 없음).
/// 세로축 하나(mmHg)에 수축기·이완기 두 선, 140/90 기준선. 가로축은 날짜 간격을 그대로 반영한다.
/// </summary>
public partial class BpTrendChart
{
    private const double Width = 340;
    private const double Height = 210;
    private const double PlotLeft = 34;
    private const double PlotRight = Width - 40;
    private const double PlotTop = 10;
    private const double PlotBottom = Height - 24;

    /// <summary>
    /// 점이 이보다 많으면 모든 점의 동그라미를 그리지 않는다 (선택한 점·마지막 점만).
    /// 촘촘한 점의 바탕색 테두리가 선을 끊어 점선처럼 보이기 때문이다.
    /// </summary>
    private const int MaxMarkers = 10;

    /// <summary>끝 값 두 개가 이보다 가까우면 겹치지 않게 벌린다</summary>
    private const double MinLabelGap = 14;

    private int _yMin;
    private int _yMax;
    private IReadOnlyList<int> _yTicks = [];
    private IReadOnlyList<int> _xLabels = [];
    private IReadOnlyList<DailyBp>? _lastDays;

    /// <summary>날짜 오름차순 일별 평균</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<DailyBp> Days { get; set; } = [];

    private int? SelectedIndex { get; set; }

    private DailyBp? Selected => SelectedIndex is { } i && i < Days.Count ? Days[i] : null;

    private string AriaLabel => Days.Count == 0
        ? "기록 없음"
        : $"일별 평균 혈압 {Days.Count}일. 마지막 날 {Round(Days[^1].Systolic)}/{Round(Days[^1].Diastolic)}. 같은 값은 아래 표로 볼 수 있습니다.";

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(_lastDays, Days))
        {
            return;
        }
        _lastDays = Days;

        (_yMin, _yMax) = ChartScale.YDomain(Days.SelectMany(d => new[] { d.Systolic, d.Diastolic }));
        _yTicks = ChartScale.YTicks(_yMin, _yMax);
        _xLabels = ChartScale.XLabelIndexes(Days.Count);
        SelectedIndex = Days.Count == 0 ? null : Days.Count - 1; // 기본은 가장 최근 날
    }

    private double X(int index)
    {
        if (Days.Count <= 1)
        {
            return (PlotLeft + PlotRight) / 2;
        }
        var span = (Days[^1].Date - Days[0].Date).TotalDays;
        var offset = (Days[index].Date - Days[0].Date).TotalDays;
        return PlotLeft + offset / span * (PlotRight - PlotLeft);
    }

    private double Y(double value) =>
        PlotTop + (_yMax - value) / (_yMax - _yMin) * (PlotBottom - PlotTop);

    private string PathOf(Func<DailyBp, double> value) =>
        string.Join(' ', Days.Select((d, i) => $"{(i == 0 ? 'M' : 'L')}{F(X(i))},{F(Y(value(d)))}"));

    /// <summary>마지막 점(기본 선택)의 세로선은 오른쪽 축처럼 보여서, 다른 날을 골랐을 때만 긋는다.</summary>
    private bool ShowCrosshair => SelectedIndex is { } i && i != Days.Count - 1;

    private bool ShowMarker(int index) =>
        Days.Count <= MaxMarkers || index == SelectedIndex || index == Days.Count - 1;

    private (double Left, double Right) HitBand(int index)
    {
        var left = index == 0 ? PlotLeft : (X(index - 1) + X(index)) / 2;
        var right = index == Days.Count - 1 ? PlotRight : (X(index) + X(index + 1)) / 2;
        return (left, Math.Max(right, left + 1));
    }

    private (double Sys, double Dia) EndLabelYs()
    {
        var sys = Y(Days[^1].Systolic);
        var dia = Y(Days[^1].Diastolic);
        var gap = dia - sys;
        if (gap < MinLabelGap)
        {
            var shift = (MinLabelGap - gap) / 2;
            sys -= shift;
            dia += shift;
        }
        return (sys, dia);
    }

    private void Select(int index) => SelectedIndex = index;

    private void OnKeyDown(KeyboardEventArgs e)
    {
        if (Days.Count == 0)
        {
            return;
        }
        var current = SelectedIndex ?? Days.Count - 1;
        SelectedIndex = e.Key switch
        {
            "ArrowLeft" => Math.Max(0, current - 1),
            "ArrowRight" => Math.Min(Days.Count - 1, current + 1),
            "Home" => 0,
            "End" => Days.Count - 1,
            _ => current,
        };
    }

    private static string Round(double value) => Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

    /// <summary>SVG 좌표는 문화권과 관계없이 소수점 '.'</summary>
    private static string F(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
}
