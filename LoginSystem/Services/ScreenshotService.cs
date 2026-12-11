using System.Text;

namespace LoginSystem.Services;

public class ScreenshotService
{
    public const long MaxBytes = 2 * 1024 * 1024;
    private const string WebFolder = "/uploads/screenshots/";

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly HashSet<string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp" };

    private readonly IWebHostEnvironment _env;

    public ScreenshotService(IWebHostEnvironment env) => _env = env;

    /// <summary>Returns an error message, or null when the file is acceptable.</summary>
    public async Task<string?> ValidateAsync(IFormFile file)
    {
        if (file.Length == 0) return "The screenshot file is empty.";
        if (file.Length > MaxBytes) return "The screenshot must be 2 MB or smaller.";

        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(ext))
            return "The screenshot must be a jpg, jpeg, png or webp image.";

        if (!AllowedContentTypes.Contains(file.ContentType))
            return "The screenshot must be a jpg, jpeg, png or webp image.";

        // Check the real file signature too, so a renamed non-image is rejected.
        var header = new byte[12];
        int read;
        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        }

        bool signatureOk = ext.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".webp" => read >= 12
                       && Encoding.ASCII.GetString(header, 0, 4) == "RIFF"
                       && Encoding.ASCII.GetString(header, 8, 4) == "WEBP",
            _ => false
        };

        return signatureOk ? null : "The file is not a valid image.";
    }

    /// <summary>Saves a validated file and returns its web path (/uploads/screenshots/GUID.ext).</summary>
    public async Task<string> SaveAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = Guid.NewGuid().ToString("N") + ext;

        var folder = Path.Combine(_env.WebRootPath, "uploads", "screenshots");
        Directory.CreateDirectory(folder);

        await using var fs = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew);
        await file.CopyToAsync(fs);

        return WebFolder + fileName;
    }

    public void Delete(string? webPath)
    {
        if (string.IsNullOrEmpty(webPath) || !webPath.StartsWith(WebFolder, StringComparison.Ordinal)) return;

        var fileName = Path.GetFileName(webPath);   // strips any path tricks
        var full = Path.Combine(_env.WebRootPath, "uploads", "screenshots", fileName);
        try { if (File.Exists(full)) File.Delete(full); } catch { /* best effort */ }
    }
}