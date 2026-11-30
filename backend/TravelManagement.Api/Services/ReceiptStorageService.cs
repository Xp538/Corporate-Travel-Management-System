namespace TravelManagement.Api.Services;

public interface IReceiptStorageService
{
    Task<(string StoredFileName, string RelativeStorageKey, string ContentType, long SizeBytes)> SaveReceiptAsync(IFormFile file);
    (FileStream? Stream, string ContentType)? GetReceiptStream(string relativeStorageKey);
    void DeleteReceipt(string relativeStorageKey);
}

public class ReceiptStorageService : IReceiptStorageService
{
    private readonly string _storageDirectory;
    private readonly long _maxFileSizeBytes;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf",
        ".jpg",
        ".jpeg",
        ".png"
    };

    private static readonly Dictionary<string, string> ContentTypeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".pdf", "application/pdf" },
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".png", "image/png" }
    };

    public ReceiptStorageService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredPath = configuration["Storage:ReceiptFolder"] ?? "Storage/Receipts";
        _maxFileSizeBytes = configuration.GetValue<long>("Storage:MaxFileSizeBytes", 5242880);

        _storageDirectory = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);

        if (!Directory.Exists(_storageDirectory))
        {
            Directory.CreateDirectory(_storageDirectory);
        }
    }

    public async Task<(string StoredFileName, string RelativeStorageKey, string ContentType, long SizeBytes)> SaveReceiptAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("Uploaded file is empty.");
        }

        if (file.Length > _maxFileSizeBytes)
        {
            var maxMb = _maxFileSizeBytes / (1024 * 1024);
            throw new ArgumentException($"File size exceeds maximum allowed limit of {maxMb} MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ArgumentException("Only PDF, JPG, JPEG, and PNG files are accepted.");
        }

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var relativeStorageKey = Path.Combine("Receipts", storedFileName).Replace("\\", "/");
        var physicalPath = Path.Combine(_storageDirectory, storedFileName);

        using (var stream = new FileStream(physicalPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream);
        }

        var contentType = ContentTypeMap.TryGetValue(extension, out var mapped)
            ? mapped
            : file.ContentType;

        return (storedFileName, relativeStorageKey, contentType, file.Length);
    }

    public (FileStream? Stream, string ContentType)? GetReceiptStream(string relativeStorageKey)
    {
        if (string.IsNullOrWhiteSpace(relativeStorageKey))
        {
            return null;
        }

        var fileName = Path.GetFileName(relativeStorageKey);
        var physicalPath = Path.Combine(_storageDirectory, fileName);

        if (!File.Exists(physicalPath))
        {
            return null;
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var contentType = ContentTypeMap.TryGetValue(extension, out var mapped)
            ? mapped
            : "application/octet-stream";

        var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return (stream, contentType);
    }

    public void DeleteReceipt(string relativeStorageKey)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(relativeStorageKey)) return;
            var fileName = Path.GetFileName(relativeStorageKey);
            var physicalPath = Path.Combine(_storageDirectory, fileName);
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }
        }
        catch
        {
            // Do not block database operation on disk cleanup failure
        }
    }
}
