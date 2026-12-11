using BpRecord.Core.Common;
using SQLite;

namespace BpRecord.Core.Models;

/// <summary>GLUCOSE_RECORD 한 행 (R1)</summary>
public sealed class GlucoseReading
{
    [Column("ID")] public long Id { get; set; }
    [Column("MEASURED_AT")] public string MeasuredAt { get; set; } = "";
    [Column("GLUCOSE")] public int Glucose { get; set; }
    [Column("TIMING")] public string Timing { get; set; } = GlucoseTimings.Random;
    [Column("MEMO")] public string? Memo { get; set; }
    [Column("CREATED_AT")] public string CreatedAt { get; set; } = "";
    [Column("UPDATED_AT")] public string UpdatedAt { get; set; } = "";

    [Ignore] public DateTime MeasuredAtValue => DbTime.FromDb(MeasuredAt);

    public GlucoseReading Clone() => (GlucoseReading)MemberwiseClone();
}

/// <summary>GLUCOSE_RECORD.TIMING 코드 (DDL CHECK 와 동일)</summary>
public static class GlucoseTimings
{
    public const string Fasting = "FASTING";
    public const string BeforeMeal = "BEFORE_MEAL";
    public const string AfterMeal2H = "AFTER_MEAL_2H";
    public const string Bedtime = "BEDTIME";
    public const string Random = "RANDOM";

    public static readonly IReadOnlyList<string> All = [Fasting, BeforeMeal, AfterMeal2H, Bedtime, Random];

    public static bool IsValid(string? code) => code is not null && All.Contains(code);

    public static string Label(string code) => code switch
    {
        Fasting => "공복",
        BeforeMeal => "식전",
        AfterMeal2H => "식후 2시간",
        Bedtime => "취침 전",
        Random => "임의",
        _ => code,
    };
}
