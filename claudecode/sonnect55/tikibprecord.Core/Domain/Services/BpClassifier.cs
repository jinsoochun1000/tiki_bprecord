using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Enums;

namespace tikibprecord.Core.Domain.Services;

/// <summary>혈압 단계 판정. 수축기·이완기가 다른 단계에 걸리면 높은 쪽 단계를 돌려준다.</summary>
public static class BpClassifier
{
    public static BpStage Classify(int systolic, int diastolic)
    {
        var bySystolic = systolic switch
        {
            >= BpStageCriteria.SystolicStage2 => BpStage.Stage2,
            >= BpStageCriteria.SystolicStage1 => BpStage.Stage1,
            >= BpStageCriteria.SystolicPreHypertension => BpStage.PreHypertension,
            >= BpStageCriteria.SystolicElevated => BpStage.Elevated,
            _ => BpStage.Normal,
        };

        // 이완기에는 '주의' 단계가 없다 (주의 = 수축기 120~129 그리고 이완기 80 미만)
        var byDiastolic = diastolic switch
        {
            >= BpStageCriteria.DiastolicStage2 => BpStage.Stage2,
            >= BpStageCriteria.DiastolicStage1 => BpStage.Stage1,
            >= BpStageCriteria.DiastolicPreHypertension => BpStage.PreHypertension,
            _ => BpStage.Normal,
        };

        return bySystolic > byDiastolic ? bySystolic : byDiastolic;
    }

    /// <summary>화면 표시용 한국어 이름 (색만으로 구분하지 않도록 항상 함께 표시)</summary>
    public static string ToLabel(this BpStage stage) => stage switch
    {
        BpStage.Normal => "정상",
        BpStage.Elevated => "주의",
        BpStage.PreHypertension => "고혈압 전단계",
        BpStage.Stage1 => "고혈압 1기",
        BpStage.Stage2 => "고혈압 2기",
        _ => throw new ArgumentOutOfRangeException(nameof(stage)),
    };
}
