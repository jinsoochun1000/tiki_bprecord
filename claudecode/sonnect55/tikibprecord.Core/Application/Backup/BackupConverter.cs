using System.Globalization;
using System.Text;
using System.Text.Json;
using tikibprecord.Core.Domain.Constants;
using tikibprecord.Core.Domain.Entities;
using tikibprecord.Core.Domain.Services;
using static tikibprecord.Core.Domain.Constants.MeasurementLimits;

namespace tikibprecord.Core.Application.Backup;

/// <summary>엔터티 ↔ 백업 JSON 변환과 가져오기 검증 (MAUI·DB 독립)</summary>
public static class BackupConverter
{
    private const int MaxReportedErrors = 5;

    public static BackupDocument ToDocument(
        IReadOnlyList<BpRecord> bp, IReadOnlyList<GlucoseRecord> glucose, IReadOnlyDictionary<string, string?> settings, DateTime exportedAt) => new()
    {
        App = BackupFormat.AppName,
        SchemaVersion = BackupFormat.CurrentSchemaVersion,
        ExportedAt = Format(exportedAt),
        Counts = new BackupCounts { Bp = bp.Count, Glucose = glucose.Count },
        BpRecords = bp.OrderBy(r => r.MeasuredAt).ThenBy(r => r.Id).Select(r => new BpRecordDto
        {
            MeasuredAt = Format(r.MeasuredAt),
            Systolic = r.Systolic,
            Diastolic = r.Diastolic,
            Pulse = r.Pulse,
            Arm = r.Arm?.ToCode(),
            TimeTag = r.TimeTag,
            Memo = r.Memo,
            CreatedAt = Format(r.CreatedAt),
            UpdatedAt = Format(r.UpdatedAt),
        }).ToList(),
        GlucoseRecords = glucose.OrderBy(r => r.MeasuredAt).ThenBy(r => r.Id).Select(r => new GlucoseRecordDto
        {
            MeasuredAt = Format(r.MeasuredAt),
            Glucose = r.Glucose,
            Timing = r.Timing.ToCode(),
            Memo = r.Memo,
            CreatedAt = Format(r.CreatedAt),
            UpdatedAt = Format(r.UpdatedAt),
        }).ToList(),
        // 마지막 백업 시각은 파일마다 다르므로 넣지 않는다
        Settings = settings.Where(kv => kv.Key != SettingKeys.LastBackupAt).ToDictionary(kv => kv.Key, kv => kv.Value),
    };

    public static byte[] Serialize(BackupDocument document) =>
        JsonSerializer.SerializeToUtf8Bytes(document, BackupJsonContext.Default.BackupDocument);

    /// <summary>파일 내용을 읽어 문서로 바꾼다. 암호화 파일이면 비밀번호가 필요하다.</summary>
    public static BackupDocument Parse(byte[] data, string? password)
    {
        if (BackupCrypto.IsEncrypted(data))
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new BackupException(BackupErrorKind.PasswordRequired, "비밀번호로 잠긴 백업 파일입니다. 비밀번호를 입력해 주세요.");
            }
            data = BackupCrypto.Decrypt(data, password);
        }

        BackupDocument? document;
        try
        {
            document = JsonSerializer.Deserialize(data, BackupJsonContext.Default.BackupDocument);
        }
        catch (JsonException)
        {
            throw new BackupException(BackupErrorKind.InvalidFormat, "혈압수첩 백업 파일이 아닙니다. (JSON 형식 오류)");
        }

        if (document is null || document.App != BackupFormat.AppName)
        {
            throw new BackupException(BackupErrorKind.WrongApp, "혈압수첩 백업 파일이 아닙니다.");
        }
        if (document.SchemaVersion > BackupFormat.CurrentSchemaVersion)
        {
            throw new BackupException(BackupErrorKind.NewerVersion, "더 새로운 버전의 앱에서 만든 백업입니다. 앱을 업데이트하세요.");
        }
        if (document.SchemaVersion < 1)
        {
            throw new BackupException(BackupErrorKind.InvalidFormat, "백업 파일의 버전 정보가 올바르지 않습니다.");
        }

        return Upgrade(document);
    }

    /// <summary>구 버전 스키마를 현재 버전으로 바꾸는 변환기. 현재는 v1 만 있으므로 그대로 둔다.</summary>
    private static BackupDocument Upgrade(BackupDocument document)
    {
        // 예: if (document.SchemaVersion == 1) { ...v2 로 변환...; document.SchemaVersion = 2; }
        return document;
    }

    /// <summary>모든 행을 검증해 엔터티로 바꾼다. 한 건이라도 틀리면 행 번호를 담아 예외를 던진다.</summary>
    public static (List<BpRecord> Bp, List<GlucoseRecord> Glucose) ToEntities(BackupDocument document)
    {
        var errors = new List<string>();
        var bp = new List<BpRecord>();
        var glucose = new List<GlucoseRecord>();

        var bpRows = document.BpRecords ?? [];
        for (var i = 0; i < bpRows.Count; i++)
        {
            var row = bpRows[i];
            var problem = ValidateBp(row);
            if (problem is not null)
            {
                errors.Add($"혈압 {i + 1}번째 기록: {problem}");
                continue;
            }
            bp.Add(new BpRecord
            {
                MeasuredAt = ParseDateTime(row.MeasuredAt)!.Value,
                Systolic = row.Systolic,
                Diastolic = row.Diastolic,
                Pulse = row.Pulse,
                Arm = row.Arm is null ? null : CodeValues.ToMeasureArm(row.Arm),
                TimeTag = TextNormalizer.Normalize(row.TimeTag),
                Memo = TextNormalizer.Normalize(row.Memo),
                CreatedAt = ParseDateTime(row.CreatedAt) ?? default,
                UpdatedAt = ParseDateTime(row.UpdatedAt) ?? default,
            });
        }

        var glucoseRows = document.GlucoseRecords ?? [];
        for (var i = 0; i < glucoseRows.Count; i++)
        {
            var row = glucoseRows[i];
            var problem = ValidateGlucose(row);
            if (problem is not null)
            {
                errors.Add($"혈당 {i + 1}번째 기록: {problem}");
                continue;
            }
            glucose.Add(new GlucoseRecord
            {
                MeasuredAt = ParseDateTime(row.MeasuredAt)!.Value,
                Glucose = row.Glucose,
                Timing = CodeValues.ToGlucoseTiming(row.Timing!),
                Memo = TextNormalizer.Normalize(row.Memo),
                CreatedAt = ParseDateTime(row.CreatedAt) ?? default,
                UpdatedAt = ParseDateTime(row.UpdatedAt) ?? default,
            });
        }

        if (errors.Count > 0)
        {
            var shown = string.Join("\n", errors.Take(MaxReportedErrors));
            var more = errors.Count > MaxReportedErrors ? $"\n외 {errors.Count - MaxReportedErrors}건" : "";
            throw new BackupException(BackupErrorKind.InvalidRows,
                $"올바르지 않은 기록이 {errors.Count}건 있어 가져오지 않았습니다.\n{shown}{more}");
        }

        return (bp, glucose);
    }

    public static ImportPreview Preview(BackupDocument document)
    {
        var dates = (document.BpRecords ?? []).Select(r => ParseDateTime(r.MeasuredAt))
            .Concat((document.GlucoseRecords ?? []).Select(r => ParseDateTime(r.MeasuredAt)))
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToList();

        return new ImportPreview(
            document.BpRecords?.Count ?? 0,
            document.GlucoseRecords?.Count ?? 0,
            dates.Count == 0 ? null : dates.Min(),
            dates.Count == 0 ? null : dates.Max(),
            ParseDateTime(document.ExportedAt));
    }

    /// <summary>보기용 CSV (UTF-8 BOM). 엑셀 수식으로 해석되지 않도록 위험한 첫 글자는 막는다.</summary>
    public static byte[] ToCsv(IReadOnlyList<BpRecord> bp, IReadOnlyList<GlucoseRecord> glucose)
    {
        var sb = new StringBuilder();
        sb.AppendLine("구분,측정일시,수축기,이완기,심박수,혈압 단계,혈당(mg/dL),측정 시점,측정 팔,시간대,메모");

        var rows = bp.Select(r => (r.MeasuredAt, Line: Join(
                "혈압", Format(r.MeasuredAt), r.Systolic.ToString(), r.Diastolic.ToString(), r.Pulse?.ToString(),
                BpClassifier.Classify(r.Systolic, r.Diastolic).ToLabel(), null, null,
                r.Arm switch { Domain.Enums.MeasureArm.Left => "왼팔", Domain.Enums.MeasureArm.Right => "오른팔", _ => null },
                r.TimeTag, r.Memo)))
            .Concat(glucose.Select(r => (r.MeasuredAt, Line: Join(
                "혈당", Format(r.MeasuredAt), null, null, null, null, r.Glucose.ToString(), GlucoseTimingLabel(r.Timing),
                null, null, r.Memo))))
            .OrderBy(x => x.MeasuredAt);

        foreach (var (_, line) in rows)
        {
            sb.AppendLine(line);
        }

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    public static string GlucoseTimingLabel(Domain.Enums.GlucoseTiming timing) =>
        Domain.Services.GlucoseRules.ToLabel(timing);

    public static string Format(DateTime value) => value.ToString(CodeValues.DateTimeFormat, CultureInfo.InvariantCulture);

    public static DateTime? ParseDateTime(string? text) =>
        DateTime.TryParseExact(text, CodeValues.DateTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            ? value
            : null;

    private static string? ValidateBp(BpRecordDto row)
    {
        if (ParseDateTime(row.MeasuredAt) is null) return "측정일시 형식이 올바르지 않습니다";
        if (!BpValueRules.IsSystolicInRange(row.Systolic)) return $"수축기는 {SystolicMin}~{SystolicMax} 사이여야 합니다";
        if (!BpValueRules.IsDiastolicInRange(row.Diastolic)) return $"이완기는 {DiastolicMin}~{DiastolicMax} 사이여야 합니다";
        if (row.Systolic <= row.Diastolic) return "수축기가 이완기보다 커야 합니다";
        if (row.Pulse is { } p && !BpValueRules.IsPulseInRange(p)) return $"심박수는 {PulseMin}~{PulseMax} 사이여야 합니다";
        if (row.Arm is not (null or "L" or "R")) return "측정 팔 값이 올바르지 않습니다";
        if (row.CreatedAt is not null && ParseDateTime(row.CreatedAt) is null) return "생성일시 형식이 올바르지 않습니다";
        if (row.UpdatedAt is not null && ParseDateTime(row.UpdatedAt) is null) return "수정일시 형식이 올바르지 않습니다";
        return null;
    }

    private static string? ValidateGlucose(GlucoseRecordDto row)
    {
        if (ParseDateTime(row.MeasuredAt) is null) return "측정일시 형식이 올바르지 않습니다";
        if (row.Glucose is < GlucoseMin or > GlucoseMax) return $"혈당은 {GlucoseMin}~{GlucoseMax} 사이여야 합니다";
        if (row.Timing is null || !CodeValues.GlucoseTimingCodes.Contains(row.Timing)) return "측정 시점 값이 올바르지 않습니다";
        if (row.CreatedAt is not null && ParseDateTime(row.CreatedAt) is null) return "생성일시 형식이 올바르지 않습니다";
        if (row.UpdatedAt is not null && ParseDateTime(row.UpdatedAt) is null) return "수정일시 형식이 올바르지 않습니다";
        return null;
    }

    private static string Join(params string?[] cells) => string.Join(",", cells.Select(Escape));

    private static string Escape(string? cell)
    {
        if (string.IsNullOrEmpty(cell))
        {
            return string.Empty;
        }
        // 값으로 쓰는 숫자·날짜 외의 글자가 = + - @ 로 시작하면 수식 실행을 막는다
        if (cell[0] is '=' or '+' or '-' or '@' or '\t' or '\r' && !double.TryParse(cell, out _))
        {
            cell = "'" + cell;
        }
        return cell.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{cell.Replace("\"", "\"\"")}\"" : cell;
    }
}
