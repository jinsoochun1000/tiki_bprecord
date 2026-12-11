using TikiBp.Domain.Entities;
using TikiBp.Domain.Enums;

namespace TikiBp.Domain.Services;

public sealed record HealthEvaluationResult(
    HealthStatusLevel Level,
    string Label,
    string Description);

/// <summary>
/// 혈압·혈당 수치의 정상/주의/위험 판별 도메인 서비스
/// </summary>
public static class HealthStatusEvaluator
{
    public static HealthEvaluationResult EvaluateBloodPressure(int? systolic, int? diastolic)
    {
        if (!systolic.HasValue && !diastolic.HasValue)
        {
            return new HealthEvaluationResult(HealthStatusLevel.Unknown, "미측정", "혈압 미입력");
        }

        var sys = systolic ?? 0;
        var dia = diastolic ?? 0;

        if (sys >= 140 || dia >= 90 || (systolic.HasValue && sys < 90) || (diastolic.HasValue && dia < 60))
        {
            var desc = (systolic.HasValue && sys < 90) || (diastolic.HasValue && dia < 60)
                ? "저혈압 범위"
                : "고혈압 위험 (140/90 이상)";
            return new HealthEvaluationResult(HealthStatusLevel.Danger, "위험", desc);
        }

        if (sys >= 120 || dia >= 80)
        {
            return new HealthEvaluationResult(HealthStatusLevel.Caution, "주의", "주의 혈압 (120~139 / 80~89)");
        }

        return new HealthEvaluationResult(HealthStatusLevel.Normal, "정상", "정상 혈압 (120/80 미만)");
    }

    public static HealthEvaluationResult EvaluateBloodSugar(int? bloodSugar, MeasureTiming timing)
    {
        if (!bloodSugar.HasValue)
        {
            return new HealthEvaluationResult(HealthStatusLevel.Unknown, "미측정", "혈당 미입력");
        }

        var value = bloodSugar.Value;
        if (value < 70)
        {
            return new HealthEvaluationResult(HealthStatusLevel.Danger, "위험", "저혈당 위험 (70 미만)");
        }

        var isFasting = timing is MeasureTiming.UponWaking or MeasureTiming.Fasting;
        if (isFasting)
        {
            if (value >= 126)
                return new HealthEvaluationResult(HealthStatusLevel.Danger, "위험", "공복 고혈당 (126 이상)");
            if (value >= 100)
                return new HealthEvaluationResult(HealthStatusLevel.Caution, "주의", "공복혈당 주의 (100~125)");
            return new HealthEvaluationResult(HealthStatusLevel.Normal, "정상", "공복 정상 (100 미만)");
        }

        if (value >= 200)
            return new HealthEvaluationResult(HealthStatusLevel.Danger, "위험", "식후 고혈당 (200 이상)");
        if (value >= 140)
            return new HealthEvaluationResult(HealthStatusLevel.Caution, "주의", "식후혈당 주의 (140~199)");
        return new HealthEvaluationResult(HealthStatusLevel.Normal, "정상", "식후 정상 (140 미만)");
    }

    public static HealthEvaluationResult EvaluateOverall(HealthLog log)
    {
        var bp = EvaluateBloodPressure(log.Systolic, log.Diastolic);
        var bs = EvaluateBloodSugar(log.BloodSugar, log.MeasureTiming);

        if (bp.Level == HealthStatusLevel.Danger || bs.Level == HealthStatusLevel.Danger)
        {
            var reason = bp.Level == HealthStatusLevel.Danger ? bp.Description : bs.Description;
            return new HealthEvaluationResult(HealthStatusLevel.Danger, "위험", reason);
        }

        if (bp.Level == HealthStatusLevel.Caution || bs.Level == HealthStatusLevel.Caution)
        {
            var reason = bp.Level == HealthStatusLevel.Caution ? bp.Description : bs.Description;
            return new HealthEvaluationResult(HealthStatusLevel.Caution, "주의", reason);
        }

        if (bp.Level == HealthStatusLevel.Normal || bs.Level == HealthStatusLevel.Normal)
        {
            return new HealthEvaluationResult(HealthStatusLevel.Normal, "정상", "안정적인 수치입니다");
        }

        return new HealthEvaluationResult(HealthStatusLevel.Unknown, "기록", "심박수 또는 메모 기록");
    }
}
