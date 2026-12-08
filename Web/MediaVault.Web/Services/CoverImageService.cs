using MediaVault.Web.Services.Interfaces;

namespace MediaVault.Web.Services;

public class CoverImageService : ICoverImageService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private const string CoversRelativePrefix = "/images/covers/";

    private static readonly Dictionary<string, string> AllowedExtensionMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
    };

    private readonly IWebHostEnvironment environment;

    public CoverImageService(IWebHostEnvironment environment)
    {
        this.environment = environment;
    }

    public string? ValidateCover(IFormFile file)
    {
        if (file == null || file.Length <= 0)
        {
            return "Uploaded cover image file is empty.";
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return "Cover image file size must not exceed 5 MB.";
        }

        string extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedExtensionMimeTypes.TryGetValue(extension, out string? expectedMimeType))
        {
            return "Only .jpg, .jpeg, .png, and .webp cover images are allowed.";
        }

        string normalizedContentType = (file.ContentType ?? string.Empty).Trim();
        if (!string.Equals(normalizedContentType, expectedMimeType, StringComparison.OrdinalIgnoreCase))
        {
            return "The uploaded file content type does not match a supported image format.";
        }

        return null;
    }

    public async Task<CoverImageSaveResult> SaveCoverAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        string? validationError = this.ValidateCover(file);
        if (validationError != null)
        {
            return CoverImageSaveResult.Failure(validationError);
        }

        string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        string fileName = $"{Guid.NewGuid():D}{extension}";
        string coversDirectory = this.GetCoversDirectoryPath();

        Directory.CreateDirectory(coversDirectory);

        string destinationPath = Path.Combine(coversDirectory, fileName);
        await using (var stream = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return CoverImageSaveResult.Success($"{CoversRelativePrefix}{fileName}");
    }

    public void DeleteCustomCover(string? coverImageUrl)
    {
        if (string.IsNullOrWhiteSpace(coverImageUrl) ||
            !coverImageUrl.StartsWith(CoversRelativePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string fileName = coverImageUrl[CoversRelativePrefix.Length..];
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            fileName.Contains("..", StringComparison.Ordinal))
        {
            return;
        }

        string extension = Path.GetExtension(fileName);
        string nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);

        // Protect seeded cover files and placeholder SVG: only delete files using a GUID filename.
        if (!AllowedExtensionMimeTypes.ContainsKey(extension) ||
            !Guid.TryParseExact(nameWithoutExtension, "D", out _))
        {
            return;
        }

        string coversDirectory = Path.GetFullPath(this.GetCoversDirectoryPath());
        string targetPath = Path.GetFullPath(Path.Combine(coversDirectory, fileName));

        if (!targetPath.StartsWith(coversDirectory + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return;
        }

        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }
    }

    private string GetCoversDirectoryPath()
        => Path.Combine(this.environment.WebRootPath, "images", "covers");
}
