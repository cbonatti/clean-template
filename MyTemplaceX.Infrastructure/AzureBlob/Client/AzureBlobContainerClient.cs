using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;

namespace MyTemplaceX.Infrastructure.AzureBlob.Client;

/// <summary>
/// Wraps Azure <see cref="BlobContainerClient"/> to implement <see cref="IBlobContainerClient"/>.
/// </summary>
public class AzureBlobContainerClient : IBlobContainerClient
{
    private readonly BlobContainerClient _client;

    internal AzureBlobContainerClient(BlobContainerClient client)
    {
        _client = client;
    }

    /// <inheritdoc />
    public IBlobClient GetBlobClient(string blobName)
    {
        BlobClient blobClient = _client.GetBlobClient(blobName);
        return new AzureBlobClient(blobClient);
    }

    /// <inheritdoc />
    public async Task CreateIfNotExistsAsync(PublicAccessType publicAccessType = PublicAccessType.None, CancellationToken cancellationToken = default)
    {
        await _client.CreateIfNotExistsAsync(publicAccessType, cancellationToken: cancellationToken);
    }
}
