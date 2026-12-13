using System.Text.Json.Serialization;

namespace tikibprecord.Core.Application.Backup;

/// <summary>백업 JSON 파일 구조 (Rules_tikibprecord.md §7.1)</summary>
public sealed class BackupDocument
{
    [JsonPropertyName("app")]
    public string? App { get; set; }

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; }

    [JsonPropertyName("exportedAt")]
    public string? ExportedAt { get; set; }

    [JsonPropertyName("counts")]
    public BackupCounts? Counts { get; set; }

    [JsonPropertyName("tikibprecords")]
    public List<BpRecordDto>? BpRecords { get; set; }

    [JsonPropertyName("glucoseRecords")]
    public List<GlucoseRecordDto>? GlucoseRecords { get; set; }

    [JsonPropertyName("settings")]
    public Dictionary<string, string?>? Settings { get; set; }
}

public sealed class BackupCounts
{
    [JsonPropertyName("bp")]
    public int Bp { get; set; }

    [JsonPropertyName("glucose")]
    public int Glucose { get; set; }
}

public sealed class BpRecordDto
{
    [JsonPropertyName("measuredAt")]
    public string? MeasuredAt { get; set; }

    [JsonPropertyName("systolic")]
    public int Systolic { get; set; }

    [JsonPropertyName("diastolic")]
    public int Diastolic { get; set; }

    [JsonPropertyName("pulse")]
    public int? Pulse { get; set; }

    [JsonPropertyName("arm")]
    public string? Arm { get; set; }

    [JsonPropertyName("timeTag")]
    public string? TimeTag { get; set; }

    [JsonPropertyName("memo")]
    public string? Memo { get; set; }

    /// <summary>선택: 원래 생성 시각 (없으면 복원 시각)</summary>
    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

public sealed class GlucoseRecordDto
{
    [JsonPropertyName("measuredAt")]
    public string? MeasuredAt { get; set; }

    [JsonPropertyName("glucose")]
    public int Glucose { get; set; }

    [JsonPropertyName("timing")]
    public string? Timing { get; set; }

    [JsonPropertyName("memo")]
    public string? Memo { get; set; }

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

/// <summary>트리밍(Release)에서도 동작하도록 소스 생성 직렬화를 쓴다.</summary>
[JsonSourceGenerationOptions(WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.Never)]
[JsonSerializable(typeof(BackupDocument))]
public sealed partial class BackupJsonContext : JsonSerializerContext;
