namespace Eindproject.Services;

public static class IdentityDocumentValidator
{
    public const long MaxFileBytes = 5 * 1024 * 1024;
    public const long MaxRequestBytes = MaxFileBytes + 64 * 1024;

    public static bool IsValid(ReadOnlySpan<byte> data, string? contentType)
    {
        if (data.Length == 0 || data.Length > MaxFileBytes)
        {
            return false;
        }

        return contentType?.ToLowerInvariant() switch
        {
            "image/jpeg" => data.Length >= 3
                && data[0] == 0xff && data[1] == 0xd8 && data[2] == 0xff,
            "image/png" => data.Length >= 8
                && data[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            "image/webp" => data.Length >= 12
                && data[..4].SequenceEqual("RIFF"u8)
                && data[8..12].SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
