namespace Footynet.Models;

// A file a club attaches at registration to show that the person registering may act for the club
// (an authorisation signed by the president, sporting director or coach, a club ID card...).
// Only admins can open it, when they decide whether to approve the club. Stored in the database
// like profile photos, because the hosting has no persistent disk.
public class ClubDocument
{
    public Guid Id { get; set; }
    public Guid ClubId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    public byte[] Data { get; set; } = [];
    public DateTime UploadedAt { get; set; }
}

public static class ClubDocumentRules
{
    public const int MaxFiles = 3;
    public const int MaxBytes = 4 * 1024 * 1024;
    public const int MaxFileNameLength = 150;

    // Recognises PDF, JPEG, PNG and WebP by their signature bytes; the declared type and the file name
    // are never trusted
    public static string? DetectType(byte[]? data)
    {
        if (data == null)
            return null;
        if (data.Length >= 5 && data.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
            return "application/pdf";
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return "image/jpeg";
        if (data.Length >= 8 && data.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return "image/png";
        if (data.Length >= 12 && data.AsSpan(0, 4).SequenceEqual("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
    }

    // Keeps only the name part, without folders or control characters, and with the extension that
    // matches the detected type
    public static string CleanFileName(string? name, string contentType)
    {
        var baseName = Path.GetFileNameWithoutExtension((name ?? "").Replace('\\', '/').Split('/')[^1]);
        baseName = new string(baseName.Where(c => !char.IsControl(c) && c is not ('"' or '<' or '>' or '|' or ':' or '*' or '?')).ToArray()).Trim();
        if (baseName.Length == 0)
            baseName = "dokument";
        var extension = contentType switch
        {
            "application/pdf" => ".pdf",
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            _ => ".webp"
        };
        var maxBase = MaxFileNameLength - extension.Length;
        return (baseName.Length > maxBase ? baseName[..maxBase] : baseName) + extension;
    }
}
