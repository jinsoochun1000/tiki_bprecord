using System.Text.Json.Serialization;

namespace BpRecord.Core.Models;

/// <summary>백업 JSON 루트 (Rules §7.1)</summary>
public sealed class BackupDocument
{
    public const string AppName = "BpRecord";
    /// <summary>백업 파일 형식 버전. 형식이 바뀌면 올리고 BackupCodec 에 변환기를 추가한다.</summary>
    public const int CurrentSchemaVersion = 1;

    public string? App { get; set; }
    public int SchemaVersion { get; set; }
    public string? ExportedAt { get; set; }
    public BackupCounts? Counts { get; set; }
    public List<BpRecordDto>? BpRecords { get; set; }
    public List<GlucoseRecordDto>? GlucoseRecords { get; set; }
    public Dictionary<string, string?>? Settings { get; set; }
}

public sealed class BackupCounts
{
    public int Bp { get; set; }
    public int Glucose { get; set; }
}

public sealed class BpRecordDto
{
    public string? MeasuredAt { get; set; }
    public int? Systolic { get; set; }
    public int? Diastolic { get; set; }
    public int? Pulse { get; set; }
    public string? Arm { get; set; }
    public string? TimeTag { get; set; }
    public string? Memo { get; set; }
    /// <summary>선택 필드 (규칙 예시 외 추가). 없으면 복원 시각으로 채운다.</summary>
    public string? CreatedAt { get; set; }
    public string? UpdatedAt { get; set; }

    public static BpRecordDto From(BpReading r) => new()
    {
        MeasuredAt = r.MeasuredAt, Systolic = r.Systolic, Diastolic = r.Diastolic, Pulse = r.Pulse,
        Arm = r.Arm, TimeTag = r.TimeTag, Memo = r.Memo, CreatedAt = r.CreatedAt, UpdatedAt = r.UpdatedAt,
    };

    /// <summary>검증을 통과한 DTO 만 변환한다.</summary>
    public BpReading ToReading() => new()
    {
        MeasuredAt = MeasuredAt!, Systolic = Systolic!.Value, Diastolic = Diastolic!.Value, Pulse = Pulse,
        Arm = Arm, TimeTag = TimeTag, Memo = Memo, CreatedAt = CreatedAt ?? "", UpdatedAt = UpdatedAt ?? "",
    };
}

public sealed class GlucoseRecordDto
{
    public string? MeasuredAt { get; set; }
    public int? Glucose { get; set; }
    public string? Timing { get; set; }
    public string? Memo { get; set; }
    public string? CreatedAt { get; set; }
    public string? UpdatedAt { get; set; }

    public static GlucoseRecordDto From(GlucoseReading r) => new()
    {
        MeasuredAt = r.MeasuredAt, Glucose = r.Glucose, Timing = r.Timing, Memo = r.Memo,
        CreatedAt = r.CreatedAt, UpdatedAt = r.UpdatedAt,
    };

    public GlucoseReading ToReading() => new()
    {
        MeasuredAt = MeasuredAt!, Glucose = Glucose!.Value, Timing = Timing!, Memo = Memo,
        CreatedAt = CreatedAt ?? "", UpdatedAt = UpdatedAt ?? "",
    };
}

/// <summary>트리밍 안전한 System.Text.Json 소스 생성 컨텍스트</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.Never)]
[JsonSerializable(typeof(BackupDocument))]
internal sealed partial class BackupJsonContext : JsonSerializerContext;
