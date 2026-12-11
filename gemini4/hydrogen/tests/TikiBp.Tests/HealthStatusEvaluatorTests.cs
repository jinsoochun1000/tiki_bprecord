using TikiBp.Domain.Entities;
using TikiBp.Domain.Enums;
using TikiBp.Domain.Services;

namespace TikiBp.Tests;

public sealed class HealthStatusEvaluatorTests
{
    [Theory]
    [InlineData(115, 75, HealthStatusLevel.Normal)]
    [InlineData(125, 78, HealthStatusLevel.Caution)]
    [InlineData(118, 84, HealthStatusLevel.Caution)]
    [InlineData(142, 85, HealthStatusLevel.Danger)]
    [InlineData(130, 92, HealthStatusLevel.Danger)]
    [InlineData(85, 55, HealthStatusLevel.Danger)]
    public void EvaluateBloodPressure_ReturnsExpectedLevel(int sys, int dia, HealthStatusLevel expected)
    {
        var result = HealthStatusEvaluator.EvaluateBloodPressure(sys, dia);
        Assert.Equal(expected, result.Level);
    }

    [Theory]
    [InlineData(95, MeasureTiming.Fasting, HealthStatusLevel.Normal)]
    [InlineData(110, MeasureTiming.UponWaking, HealthStatusLevel.Caution)]
    [InlineData(130, MeasureTiming.Fasting, HealthStatusLevel.Danger)]
    [InlineData(135, MeasureTiming.PostMeal2h, HealthStatusLevel.Normal)]
    [InlineData(160, MeasureTiming.PostMeal2h, HealthStatusLevel.Caution)]
    [InlineData(210, MeasureTiming.PostMeal2h, HealthStatusLevel.Danger)]
    [InlineData(65, MeasureTiming.PostMeal2h, HealthStatusLevel.Danger)]
    public void EvaluateBloodSugar_ReturnsExpectedLevel(int sugar, MeasureTiming timing, HealthStatusLevel expected)
    {
        var result = HealthStatusEvaluator.EvaluateBloodSugar(sugar, timing);
        Assert.Equal(expected, result.Level);
    }

    [Fact]
    public void EvaluateOverall_PicksWorstLevelBetweenBpAndSugar()
    {
        var log = new HealthLog
        {
            Systolic = 115,
            Diastolic = 75,
            BloodSugar = 150,
            MeasureTiming = MeasureTiming.Fasting
        };

        var result = HealthStatusEvaluator.EvaluateOverall(log);
        Assert.Equal(HealthStatusLevel.Danger, result.Level);
    }
}
