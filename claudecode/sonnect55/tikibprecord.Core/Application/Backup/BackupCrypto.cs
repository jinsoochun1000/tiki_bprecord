using System.Security.Cryptography;
using System.Text;

namespace tikibprecord.Core.Application.Backup;

/// <summary>
/// 비밀번호 암호화 백업 (.bpbak).
/// <para>형식: "BPBAK"(5) + 버전(1) + 반복 횟수(4, LE) + salt(16) + nonce(12) + tag(16) + 암호문</para>
/// <para>키: PBKDF2-SHA256, 암호화: AES-256-GCM. 헤더 전체를 추가 인증 데이터(AAD)로 묶어 변조를 막는다.</para>
/// </summary>
public static class BackupCrypto
{
    public const int DefaultIterations = 310_000;

    private static readonly byte[] Magic = "BPBAK"u8.ToArray();
    private const byte FormatVersion = 1;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private const int HeaderSize = 5 + 1 + 4 + SaltSize + NonceSize;
    private const int MinIterations = 100_000;

    public static bool IsEncrypted(ReadOnlySpan<byte> data) =>
        data.Length >= Magic.Length && data[..Magic.Length].SequenceEqual(Magic);

    public static byte[] Encrypt(byte[] plain, string password, int iterations = DefaultIterations)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentOutOfRangeException.ThrowIfLessThan(iterations, MinIterations);

        var output = new byte[HeaderSize + TagSize + plain.Length];
        var header = output.AsSpan(0, HeaderSize);
        Magic.CopyTo(header);
        header[5] = FormatVersion;
        BitConverter.TryWriteBytes(header.Slice(6, 4), iterations);
        if (!BitConverter.IsLittleEndian)
        {
            header.Slice(6, 4).Reverse();
        }
        var salt = header.Slice(10, SaltSize);
        var nonce = header.Slice(10 + SaltSize, NonceSize);
        RandomNumberGenerator.Fill(salt);
        RandomNumberGenerator.Fill(nonce);

        var key = DeriveKey(password, salt, iterations);
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plain, output.AsSpan(HeaderSize + TagSize), output.AsSpan(HeaderSize, TagSize), header);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
        return output;
    }

    public static byte[] Decrypt(byte[] data, string password)
    {
        if (!IsEncrypted(data) || data.Length < HeaderSize + TagSize || data[5] != FormatVersion)
        {
            throw new BackupException(BackupErrorKind.InvalidFormat, "암호화 백업 파일 형식이 아닙니다.");
        }

        var header = data.AsSpan(0, HeaderSize);
        var iterationBytes = header.Slice(6, 4).ToArray();
        if (!BitConverter.IsLittleEndian)
        {
            Array.Reverse(iterationBytes);
        }
        var iterations = BitConverter.ToInt32(iterationBytes);
        if (iterations is < MinIterations or > 10_000_000)
        {
            throw new BackupException(BackupErrorKind.InvalidFormat, "암호화 백업 파일 형식이 아닙니다.");
        }

        var salt = header.Slice(10, SaltSize);
        var nonce = header.Slice(10 + SaltSize, NonceSize);
        var tag = data.AsSpan(HeaderSize, TagSize);
        var cipher = data.AsSpan(HeaderSize + TagSize);
        var plain = new byte[cipher.Length];

        var key = DeriveKey(password, salt, iterations);
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, cipher, tag, plain, header);
            return plain;
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new BackupException(BackupErrorKind.WrongPassword, "비밀번호가 맞지 않거나 파일이 손상되었습니다.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static byte[] DeriveKey(string password, ReadOnlySpan<byte> salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, KeySize);
}
