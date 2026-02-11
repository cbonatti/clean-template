namespace MyTemplaceX.Application.Abstractions.Blob;

/// <summary>
/// Blob reference format stored in DB: "container:blobName" (e.g. "profile-images:guid.png").
/// Not a full URL; use <see cref="IBlobStorageService.GetReadOnlySasUrlAsync"/> to get a display URL.
/// </summary>
public static class BlobReference
{
    public const char Separator = ':';

    public static bool TryParse(string? value, out string containerName, out string blobName)
    {
        containerName = string.Empty;
        blobName = string.Empty;
        if (string.IsNullOrEmpty(value) || value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return false;
        int sep = value.IndexOf(Separator);
        if (sep <= 0 || sep == value.Length - 1)
            return false;
        containerName = value[..sep];
        blobName = value[(sep + 1)..];
        return true;
    }

    public static bool IsBlobReference(string? value) =>
        TryParse(value, out _, out _);

    public static string Format(string containerName, string blobName) =>
        $"{containerName}{Separator}{blobName}";
}

public interface IBlobStorageService
{
    /// <summary>Uploads a file. When <paramref name="containerName"/> is null, uses the default container. For profile-images and company-logos containers, returns a blob reference (container:blobName) instead of URL.</summary>
    Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType, string? containerName = null, CancellationToken cancellationToken = default);

    Task<bool> DeleteFileAsync(string blobUrlOrReference, CancellationToken cancellationToken = default);
    Task<Stream> DownloadFileAsync(string blobUrlOrReference, CancellationToken cancellationToken = default);

    /// <summary>Generates a read-only, short-lived HTTPS SAS URL for display. <paramref name="blobReference"/> format: "container:blobName".</summary>
    /// <param name="validity">e.g. 15 minutes. Not reused; generated on demand.</param>
    Task<string?> GetReadOnlySasUrlAsync(string? blobReference, TimeSpan validity, CancellationToken cancellationToken = default);
}