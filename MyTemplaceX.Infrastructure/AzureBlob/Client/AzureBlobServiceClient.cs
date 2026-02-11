using Azure.Storage.Blobs;
using MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;

namespace MyTemplaceX.Infrastructure.AzureBlob.Client;

/// <summary>
/// Wraps Azure <see cref="BlobServiceClient"/> to implement <see cref="IBlobServiceClient"/>.
/// </summary>
public class AzureBlobServiceClient : IBlobServiceClient
{
    private readonly BlobServiceClient _client;

    internal AzureBlobServiceClient(BlobServiceClient client)
    {
        _client = client;
    }

    /// <inheritdoc />
    public IBlobContainerClient GetBlobContainerClient(string containerName)
    {
        BlobContainerClient containerClient = _client.GetBlobContainerClient(containerName);
        return new AzureBlobContainerClient(containerClient);
    }
}
