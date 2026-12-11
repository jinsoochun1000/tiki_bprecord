using BpRecord.Core.Common;
using SQLite;

namespace BpRecord.Core.Models;

/// <summary>BP_RECORD 한 행. (클래스명은 네임스페이스 BpRecord 와 충돌하지 않도록 BpReading)</summary>
public sealed class BpReading
{
    [Column("ID")] public long Id { get; set; }
    [Column("MEASURED_AT")] public string MeasuredAt { get; set; } = "";
    [Column("SYSTOLIC")] public int Systolic { get; set; }
    [Column("DIASTOLIC")] public int Diastolic { get; set; }
    [Column("PULSE")] public int? Pulse { get; set; }
    [Column("ARM")] public string? Arm { get; set; }
    [Column("TIME_TAG")] public string? TimeTag { get; set; }
    [Column("MEMO")] public string? Memo { get; set; }
    [Column("CREATED_AT")] public string CreatedAt { get; set; } = "";
    [Column("UPDATED_AT")] public string UpdatedAt { get; set; } = "";

    [Ignore] public DateTime MeasuredAtValue => DbTime.FromDb(MeasuredAt);

    public BpReading Clone() => (BpReading)MemberwiseClone();
}

/// <summary>측정 팔 코드</summary>
public static class Arms
{
    public const string Left = "L";
    public const string Right = "R";

    public static string? Label(string? arm) => arm switch
    {
        Left => "왼팔",
        Right => "오른팔",
        _ => null,
    };
}

/// <summary>
/// 혈압 측정 태그 (R4). DB 에는 화면 문구 그대로 저장한다(백업 JSON 예시 "아침"과 호환).
/// 통계의 아침/저녁 비교는 Morning/Evening 값으로 판정한다.
/// </summary>
public static class TimeTags
{
    public const string Morning = "아침";
    public const string Evening = "저녁";
    public const string BeforeMedication = "복약 전";
    public const string AfterMedication = "복약 후";
    public const string AfterExercise = "운동 후";

    public const int MaxLength = 20;

    public static readonly IReadOnlyList<string> All =
        [Morning, Evening, BeforeMedication, AfterMedication, AfterExercise];
}
