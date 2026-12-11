namespace BpRecord.Core.Services;

public enum BpStage
{
    Normal = 0,
    Elevated = 1,
    PreHypertension = 2,
    Stage1 = 3,
    Stage2 = 4,
}

/// <summary>
/// 혈압 단계 기준값 (대한고혈압학회 진료지침 분류 기본값, Rules §6). 변경은 이 클래스 한 곳에서만.
/// 각 값은 해당 단계가 "시작"되는 수치다.
/// </summary>
public static class BpStageThresholds
{
    public const int ElevatedSystolic = 120;
    public const int PreHypertensionSystolic = 130;
    public const int Stage1Systolic = 140;
    public const int Stage2Systolic = 160;

    public const int PreHypertensionDiastolic = 80;
    public const int Stage1Diastolic = 90;
    public const int Stage2Diastolic = 100;
}

public static class BpClassifier
{
    /// <summary>수축기·이완기 각각의 단계 중 높은 쪽을 돌려준다.</summary>
    public static BpStage Classify(int systolic, int diastolic)
    {
        var s = systolic switch
        {
            >= BpStageThresholds.Stage2Systolic => BpStage.Stage2,
            >= BpStageThresholds.Stage1Systolic => BpStage.Stage1,
            >= BpStageThresholds.PreHypertensionSystolic => BpStage.PreHypertension,
            >= BpStageThresholds.ElevatedSystolic => BpStage.Elevated,
            _ => BpStage.Normal,
        };
        var d = diastolic switch
        {
            >= BpStageThresholds.Stage2Diastolic => BpStage.Stage2,
            >= BpStageThresholds.Stage1Diastolic => BpStage.Stage1,
            >= BpStageThresholds.PreHypertensionDiastolic => BpStage.PreHypertension,
            _ => BpStage.Normal,
        };
        return s > d ? s : d;
    }

    public static string Label(BpStage stage) => stage switch
    {
        BpStage.Normal => "정상",
        BpStage.Elevated => "주의",
        BpStage.PreHypertension => "고혈압 전단계",
        BpStage.Stage1 => "고혈압 1기",
        BpStage.Stage2 => "고혈압 2기",
        _ => "",
    };

    /// <summary>CSS 클래스 접미사 (색상은 app.css 에서 정의)</summary>
    public static string CssKey(BpStage stage) => stage switch
    {
        BpStage.Normal => "normal",
        BpStage.Elevated => "elevated",
        BpStage.PreHypertension => "pre",
        BpStage.Stage1 => "s1",
        BpStage.Stage2 => "s2",
        _ => "normal",
    };

    /// <summary>기준값 안내 화면용 설명 행</summary>
    public static IReadOnlyList<(BpStage Stage, string Systolic, string Op, string Diastolic)> Table { get; } =
    [
        (BpStage.Normal, $"{BpStageThresholds.ElevatedSystolic} 미만", "그리고", $"{BpStageThresholds.PreHypertensionDiastolic} 미만"),
        (BpStage.Elevated, $"{BpStageThresholds.ElevatedSystolic}–{BpStageThresholds.PreHypertensionSystolic - 1}", "그리고", $"{BpStageThresholds.PreHypertensionDiastolic} 미만"),
        (BpStage.PreHypertension, $"{BpStageThresholds.PreHypertensionSystolic}–{BpStageThresholds.Stage1Systolic - 1}", "또는", $"{BpStageThresholds.PreHypertensionDiastolic}–{BpStageThresholds.Stage1Diastolic - 1}"),
        (BpStage.Stage1, $"{BpStageThresholds.Stage1Systolic}–{BpStageThresholds.Stage2Systolic - 1}", "또는", $"{BpStageThresholds.Stage1Diastolic}–{BpStageThresholds.Stage2Diastolic - 1}"),
        (BpStage.Stage2, $"{BpStageThresholds.Stage2Systolic} 이상", "또는", $"{BpStageThresholds.Stage2Diastolic} 이상"),
    ];
}
