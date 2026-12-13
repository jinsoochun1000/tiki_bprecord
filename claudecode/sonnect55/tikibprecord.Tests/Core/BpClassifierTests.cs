using tikibprecord.Core.Domain.Enums;
using tikibprecord.Core.Domain.Services;

namespace tikibprecord.Tests.Core;

public class BpClassifierTests
{
    [Theory]
    // 정상: 수축기 < 120 그리고 이완기 < 80
    [InlineData(119, 79, BpStage.Normal)]
    [InlineData(90, 60, BpStage.Normal)]
    // 주의: 수축기 120~129 그리고 이완기 < 80
    [InlineData(120, 79, BpStage.Elevated)]
    [InlineData(129, 79, BpStage.Elevated)]
    // 고혈압 전단계: 수축기 130~139 또는 이완기 80~89
    [InlineData(130, 70, BpStage.PreHypertension)]
    [InlineData(139, 79, BpStage.PreHypertension)]
    [InlineData(110, 80, BpStage.PreHypertension)]
    [InlineData(125, 89, BpStage.PreHypertension)]
    // 고혈압 1기: 수축기 140~159 또는 이완기 90~99
    [InlineData(140, 70, BpStage.Stage1)]
    [InlineData(159, 89, BpStage.Stage1)]
    [InlineData(118, 90, BpStage.Stage1)]
    [InlineData(135, 99, BpStage.Stage1)]
    // 고혈압 2기: 수축기 >= 160 또는 이완기 >= 100
    [InlineData(160, 70, BpStage.Stage2)]
    [InlineData(200, 120, BpStage.Stage2)]
    [InlineData(130, 100, BpStage.Stage2)]
    public void Classify_BoundaryValues(int systolic, int diastolic, BpStage expected)
    {
        Assert.Equal(expected, BpClassifier.Classify(systolic, diastolic));
    }

    [Theory]
    [InlineData(145, 82, BpStage.Stage1)]          // 수축기 1기 vs 이완기 전단계 → 1기
    [InlineData(122, 95, BpStage.Stage1)]          // 수축기 주의 vs 이완기 1기 → 1기
    [InlineData(165, 85, BpStage.Stage2)]
    public void Classify_DifferentStages_ReturnsHigher(int systolic, int diastolic, BpStage expected)
    {
        Assert.Equal(expected, BpClassifier.Classify(systolic, diastolic));
    }

    [Fact]
    public void ToLabel_AllStagesHaveKoreanLabel()
    {
        Assert.Equal(["정상", "주의", "고혈압 전단계", "고혈압 1기", "고혈압 2기"],
            Enum.GetValues<BpStage>().Select(s => s.ToLabel()));
    }
}
