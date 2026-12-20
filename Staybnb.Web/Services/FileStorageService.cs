namespace Staybnb.Web.Services;

public interface IFileStorageService
{
    /// <summary>Returns an error message, or null when the file is an acceptable property image.</summary>
    Task<string?> ValidateImageAsync(IFormFile file);

    /// <summary>Returns an error message, or null when the file is an acceptable guest document (image or PDF).</summary>
    Task<string?> ValidateDocumentAsync(IFormFile file);

    /// <summary>Saves a validated property image under wwwroot/uploads/properties and returns its URL.</summary>
    Task<string> SavePropertyImageAsync(IFormFile file);

    /// <summary>Saves a validated guest document under App_Data (not web-accessible) and returns the stored name.</summary>
    Task<string> SaveGuestDocumentAsync(IFormFile file);

    void DeletePropertyImage(string imageUrl);
    void DeleteGuestDocument(string storedName);

    /// <summary>Full path of a stored guest document, or null if the name is unsafe or missing.</summary>
    string? GetGuestDocumentPath(string storedName);
}

public class FileStorageService : IFileStorageService
{
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const long MaxDocumentBytes = 8 * 1024 * 1024;

    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] DocumentExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };

    private readonly string _imageDirectory;
    private readonly string _documentDirectory;

    public FileStorageService(IWebHostEnvironment env)
    {
        _imageDirectory = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "uploads", "properties");
        _documentDirectory = Path.Combine(env.ContentRootPath, "App_Data", "GuestDocuments");
    }

    public Task<string?> ValidateImageAsync(IFormFile file) =>
        ValidateAsync(file, ImageExtensions, MaxImageBytes, "image (JPG, PNG or WebP, max 5 MB)");

    public Task<string?> ValidateDocumentAsync(IFormFile file) =>
        ValidateAsync(file, DocumentExtensions, MaxDocumentBytes, "document (JPG, PNG, WebP or PDF, max 8 MB)");

    public async Task<string> SavePropertyImageAsync(IFormFile file)
    {
        Directory.CreateDirectory(_imageDirectory);
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = new FileStream(Path.Combine(_imageDirectory, name), FileMode.CreateNew);
        await file.CopyToAsync(stream);
        return "/uploads/properties/" + name;
    }

    public async Task<string> SaveGuestDocumentAsync(IFormFile file)
    {
        Directory.CreateDirectory(_documentDirectory);
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = new FileStream(Path.Combine(_documentDirectory, name), FileMode.CreateNew);
        await file.CopyToAsync(stream);
        return name;
    }

    public void DeletePropertyImage(string imageUrl)
    {
        // Only delete files we uploaded (never the bundled /images/ placeholders).
        if (!imageUrl.StartsWith("/uploads/properties/", StringComparison.Ordinal)) return;
        var name = Path.GetFileName(imageUrl);
        var path = Path.Combine(_imageDirectory, name);
        if (File.Exists(path)) File.Delete(path);
    }

    public void DeleteGuestDocument(string storedName)
    {
        var path = GetGuestDocumentPath(storedName);
        if (path != null) File.Delete(path);
    }

    public string? GetGuestDocumentPath(string storedName)
    {
        // Stored names are server-generated; reject anything that looks like a path.
        if (string.IsNullOrWhiteSpace(storedName) || storedName != Path.GetFileName(storedName)) return null;
        var path = Path.Combine(_documentDirectory, storedName);
        return File.Exists(path) ? path : null;
    }

    private static async Task<string?> ValidateAsync(IFormFile file, string[] allowedExtensions, long maxBytes, string description)
    {
        if (file == null || file.Length == 0) return "Please choose a file to upload.";
        if (file.Length > maxBytes) return $"{Path.GetFileName(file.FileName)} is too large. Upload a valid {description}.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
            return $"{Path.GetFileName(file.FileName)} is not allowed. Upload a valid {description}.";

        // Check the file signature (magic bytes), not just the extension.
        var header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (read < 4) return "The file is empty or corrupt.";
        }

        var signatureOk = extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                       && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
            ".pdf" => header[0] == '%' && header[1] == 'P' && header[2] == 'D' && header[3] == 'F',
            _ => false
        };

        return signatureOk ? null : $"{Path.GetFileName(file.FileName)} does not look like a valid {description}.";
    }
}
