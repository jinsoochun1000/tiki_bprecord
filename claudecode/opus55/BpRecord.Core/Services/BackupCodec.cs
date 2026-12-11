using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using BpRecord.Core.Common;
using BpRecord.Core.Models;

namespace BpRecord.Core.Services;

public sealed class PasswordRequiredException() : UserFacingException("암호화된 백업입니다. 비밀번호를 입력해 주세요.");

public sealed class BackupValidationException(IReadOnlyList<string> errors)
    : UserFacingException(errors.Count == 1 ? errors[0] : $"{errors[0]} 외 {errors.Count - 1}건의 오류가 있습니다.")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}

public sealed record BackupPreview(int BpCount, int GlucoseCount, string? From, string? To);

/// <summary>
/// 백업 파일 직렬화·암호화·검증 (Rules §7). MAUI·DB 비의존.
/// 암호화 형식(.bpbak): "BPBAK"(5) | ver(1) | iterations(int32 LE, 4) | salt(16) | nonce(12) | ciphertext | tag(16)
/// AES-256-GCM, 키 = PBKDF2-SHA256(password, salt, iterations), AAD = 헤더 38바이트.
/// </summary>
public static class BackupCodec
{
    private static readonly byte[] Magic = "BPBAK"u8.ToArray();
    private const byte FormatVersion = 1;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int HeaderSize = 5 + 1 + 4 + SaltSize + NonceSize;
    private const int MinIterations = 100_000;
    private const int MaxIterations = 10_000_000;

    private static readonly JsonSerializerOptions JsonOptions = new(BackupJsonContext.Default.Options)
    {
        // 한글을 \uXXXX 로 바꾸지 않아 사람이 읽을 수 있게 한다.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        TypeInfoResolver = BackupJsonContext.Default,
    };

    public static string JsonFileName(DateTime now, bool encrypted) =>
        $"bprecord_backup_{now:yyyyMMdd_HHmm}.{(encrypted ? "bpbak" : "json")}";

    public static string CsvFileName(DateTime now) => $"bprecord_{now:yyyyMMdd}.csv";

    // ---------------------------------------------------------------- 직렬화

    public static byte[] ToJsonBytes(BackupDocument doc) =>
        JsonSerializer.SerializeToUtf8Bytes(doc, JsonOptions.GetTypeInfo(typeof(BackupDocument)));

    public static bool IsEncrypted(ReadOnlySpan<byte> data) =>
        data.Length >= HeaderSize + TagSize && data[..Magic.Length].SequenceEqual(Magic);

    public static byte[] Encrypt(byte[] plain, string password, int iterations = BackupDefaults.Pbkdf2Iterations)
    {
        if (string.IsNullOrEmpty(password)) throw new UserFacingException("비밀번호를 입력해 주세요.");

        var header = new byte[HeaderSize];
        Magic.CopyTo(header, 0);
        header[5] = FormatVersion;
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(6, 4), iterations);
        var salt = header.AsSpan(10, SaltSize);
        var nonce = header.AsSpan(10 + SaltSize, NonceSize);
        RandomNumberGenerator.Fill(salt);
        RandomNumberGenerator.Fill(nonce);

        var key = DeriveKey(password, salt, iterations);
        var output = new byte[HeaderSize + plain.Length + TagSize];
        header.CopyTo(output, 0);
        try
        {
            using var gcm = new AesGcm(key, TagSize);
            gcm.Encrypt(nonce, plain, output.AsSpan(HeaderSize, plain.Length),
                output.AsSpan(HeaderSize + plain.Length, TagSize), header);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
        return output;
    }

    public static byte[] Decrypt(byte[] data, string password)
    {
        if (!IsEncrypted(data)) throw new UserFacingException("백업 파일 형식이 올바르지 않습니다.");
        if (data[5] != FormatVersion) throw new UserFacingException("더 최신 버전 앱에서 만든 백업입니다. 앱을 업데이트하세요.");

        var header = data.AsSpan(0, HeaderSize);
        var iterations = BinaryPrimitives.ReadInt32LittleEndian(header.Slice(6, 4));
        if (iterations is < MinIterations or > MaxIterations) throw new UserFacingException("백업 파일 형식이 올바르지 않습니다.");
        var salt = header.Slice(10, SaltSize);
        var nonce = header.Slice(10 + SaltSize, NonceSize);
        var cipherLen = data.Length - HeaderSize - TagSize;
        var plain = new byte[cipherLen];

        var key = DeriveKey(password, salt, iterations);
        try
        {
            using var gcm = new AesGcm(key, TagSize);
            gcm.Decrypt(nonce, data.AsSpan(HeaderSize, cipherLen), data.AsSpan(HeaderSize + cipherLen, TagSize), plain, header);
        }
        catch (AuthenticationTagMismatchException ex)
        {
            throw new UserFacingException("비밀번호가 틀렸거나 파일이 손상되었습니다.", ex);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
        return plain;
    }

    private static byte[] DeriveKey(string password, ReadOnlySpan<byte> salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, KeySize);

    // ---------------------------------------------------------------- 읽기·검증

    /// <summary>파일 바이트 → 검증된 문서. 실패 시 UserFacingException(한국어 한 줄).</summary>
    public static BackupDocument Parse(byte[] data, string? password)
    {
        if (IsEncrypted(data))
        {
            if (string.IsNullOrEmpty(password)) throw new PasswordRequiredException();
            data = Decrypt(data, password);
        }

        BackupDocument? doc;
        try
        {
            var span = data.AsSpan();
            if (span.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF])) span = span[3..];
            doc = (BackupDocument?)JsonSerializer.Deserialize(span, JsonOptions.GetTypeInfo(typeof(BackupDocument)));
        }
        catch (JsonException ex)
        {
            throw new UserFacingException("백업 파일 형식이 올바르지 않습니다. (CSV 파일은 복원할 수 없습니다)", ex);
        }

        if (doc is null) throw new UserFacingException("백업 파일 형식이 올바르지 않습니다.");
        if (doc.App != BackupDocument.AppName) throw new UserFacingException("혈압수첩(BpRecord) 백업 파일이 아닙니다.");
        if (doc.SchemaVersion > BackupDocument.CurrentSchemaVersion)
            throw new UserFacingException("더 최신 버전 앱에서 만든 백업입니다. 앱을 업데이트하세요.");
        if (doc.SchemaVersion < 1) throw new UserFacingException("백업 파일 형식이 올바르지 않습니다.");

        doc = Upgrade(doc);
        doc.BpRecords ??= [];
        doc.GlucoseRecords ??= [];
        doc.Settings ??= [];

        var errors = Validate(doc);
        if (errors.Count > 0) throw new BackupValidationException(errors);
        return doc;
    }

    /// <summary>구 버전 schemaVersion → 현재 버전 변환기 체인. (현재 v1 만 존재)</summary>
    private static BackupDocument Upgrade(BackupDocument doc)
    {
        // 예: if (doc.SchemaVersion == 1) { ...v1→v2 변환...; doc.SchemaVersion = 2; }
        return doc;
    }

    /// <summary>모든 행을 검사해 오류 목록을 돌려준다. 메시지에 측정값은 넣지 않는다.</summary>
    public static List<string> Validate(BackupDocument doc)
    {
        var errors = new List<string>();
        for (var i = 0; i < doc.BpRecords!.Count; i++)
        {
            var r = doc.BpRecords[i];
            var p = $"혈압 {i + 1}번째 기록";
            if (!DbTime.TryParse(r.MeasuredAt, out _)) errors.Add($"{p}: 측정일시 형식이 올바르지 않습니다.");
            if (r.Systolic is not (>= Limits.SystolicMin and <= Limits.SystolicMax)) errors.Add($"{p}: 수축기 값이 범위를 벗어났습니다.");
            if (r.Diastolic is not (>= Limits.DiastolicMin and <= Limits.DiastolicMax)) errors.Add($"{p}: 이완기 값이 범위를 벗어났습니다.");
            if (r.Systolic is { } s && r.Diastolic is { } d && s <= d) errors.Add($"{p}: 수축기가 이완기보다 작거나 같습니다.");
            if (r.Pulse is { } pu && pu is < Limits.PulseMin or > Limits.PulseMax) errors.Add($"{p}: 심박수 값이 범위를 벗어났습니다.");
            if (r.Arm is not (null or Arms.Left or Arms.Right)) errors.Add($"{p}: 측정 팔 값이 올바르지 않습니다.");
            if (r.TimeTag is { Length: > TimeTags.MaxLength }) errors.Add($"{p}: 태그가 너무 깁니다.");
            if (r.CreatedAt is not null && !DbTime.TryParse(r.CreatedAt, out _)) errors.Add($"{p}: 생성일시 형식이 올바르지 않습니다.");
            if (r.UpdatedAt is not null && !DbTime.TryParse(r.UpdatedAt, out _)) errors.Add($"{p}: 수정일시 형식이 올바르지 않습니다.");
        }
        for (var i = 0; i < doc.GlucoseRecords!.Count; i++)
        {
            var r = doc.GlucoseRecords[i];
            var p = $"혈당 {i + 1}번째 기록";
            if (!DbTime.TryParse(r.MeasuredAt, out _)) errors.Add($"{p}: 측정일시 형식이 올바르지 않습니다.");
            if (r.Glucose is not (>= Limits.GlucoseMin and <= Limits.GlucoseMax)) errors.Add($"{p}: 혈당 값이 범위를 벗어났습니다.");
            if (!GlucoseTimings.IsValid(r.Timing)) errors.Add($"{p}: 측정 시점 값이 올바르지 않습니다.");
            if (r.CreatedAt is not null && !DbTime.TryParse(r.CreatedAt, out _)) errors.Add($"{p}: 생성일시 형식이 올바르지 않습니다.");
            if (r.UpdatedAt is not null && !DbTime.TryParse(r.UpdatedAt, out _)) errors.Add($"{p}: 수정일시 형식이 올바르지 않습니다.");
        }
        return errors;
    }

    public static BackupPreview Preview(BackupDocument doc)
    {
        var dates = doc.BpRecords!.Select(r => r.MeasuredAt!)
            .Concat(doc.GlucoseRecords!.Select(r => r.MeasuredAt!))
            .Order(StringComparer.Ordinal).ToList();
        return new BackupPreview(doc.BpRecords!.Count, doc.GlucoseRecords!.Count,
            dates.FirstOrDefault()?[..10], dates.LastOrDefault()?[..10]);
    }

    // ---------------------------------------------------------------- CSV (보기용)

    /// <summary>엑셀·진료용 CSV. UTF-8 BOM 포함 바이트. 복원용 아님.</summary>
    public static byte[] ToCsvBytes(IEnumerable<BpReading> bp, IEnumerable<GlucoseReading> glucose)
    {
        var sb = new StringBuilder();
        sb.Append("구분,측정일시,수축기,이완기,심박수,혈압 단계,혈당(mg/dL),측정 시점,팔,태그,메모\r\n");
        var rows = bp.Select(r => (r.MeasuredAt, Line: Row(
                "혈압", r.MeasuredAt, r.Systolic.ToString(), r.Diastolic.ToString(), r.Pulse?.ToString(),
                BpClassifier.Label(BpClassifier.Classify(r.Systolic, r.Diastolic)), null, null,
                Arms.Label(r.Arm), r.TimeTag, r.Memo)))
            .Concat(glucose.Select(g => (g.MeasuredAt, Line: Row(
                "혈당", g.MeasuredAt, null, null, null, null, g.Glucose.ToString(), GlucoseTimings.Label(g.Timing),
                null, null, g.Memo))))
            .OrderBy(x => x.MeasuredAt, StringComparer.Ordinal);
        foreach (var r in rows) sb.Append(r.Line).Append("\r\n");

        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return [0xEF, 0xBB, 0xBF, .. body];
    }

    private static string Row(params string?[] cells) => string.Join(',', cells.Select(Cell));

    private static string Cell(string? v)
    {
        if (string.IsNullOrEmpty(v)) return "";
        // 엑셀 수식 주입 방지
        if (v[0] is '=' or '+' or '-' or '@' or '\t' or '\r') v = "'" + v;
        return v.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
    }
}
