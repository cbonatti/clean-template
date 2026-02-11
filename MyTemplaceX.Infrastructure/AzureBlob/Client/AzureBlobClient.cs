using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;

namespace MyTemplaceX.Infrastructure.AzureBlob.Client;

/// <summary>
/// Wraps Azure <see cref="BlobClient"/> to implement <see cref="IBlobClient"/>.
/// </summary>
public class AzureBlobClient : IBlobClient
{
    private readonly BlobClient _client;

    internal AzureBlobClient(BlobClient client)
    {
        _client = client;
    }

    /// <inheritdoc />
    public Uri Uri => _client.Uri;

    /// <inheritdoc />
    public async Task UploadAsync(Stream content, BlobUploadOptions options, CancellationToken cancellationToken = default)
    {
        await _client.UploadAsync(content, options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Response<BlobDownloadInfo>> DownloadAsync(CancellationToken cancellationToken = default)
    {
        return await _client.DownloadAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Response<bool>> DeleteIfExistsAsync(CancellationToken cancellationToken = default)
    {
        return await _client.DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Uri? GenerateReadOnlySasUri(TimeSpan validity)
    {
        if (!_client.CanGenerateSasUri)
            return null;
        string path = _client.Uri.AbsolutePath.TrimStart('/');
        int firstSlash = path.IndexOf('/');
        string containerName = firstSlash > 0 ? path[..firstSlash] : path;
        string blobName = firstSlash > 0 && firstSlash < path.Length - 1 ? path[(firstSlash + 1)..] : string.Empty;
        var builder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            BlobName = blobName,
            Resource = "b",
            ExpiresOn = DateTimeOffset.UtcNow.Add(validity),
            Protocol = (SasProtocol)1 // HttpsOnly: restrict SAS to HTTPS
        };
        builder.SetPermissions(BlobSasPermissions.Read);
        return _client.GenerateSasUri(builder);
    }
}
