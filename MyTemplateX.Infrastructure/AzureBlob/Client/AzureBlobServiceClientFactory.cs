using Azure.Storage.Blobs;
using MyTemplateX.Infrastructure.AzureBlob.Client.Interfaces;

namespace MyTemplateX.Infrastructure.AzureBlob.Client;

/// <summary>
/// Production implementation of <see cref="IBlobServiceClientFactory"/> that creates Azure SDK clients.
/// </summary>
public class AzureBlobServiceClientFactory : IBlobServiceClientFactory
{
    /// <inheritdoc />
    public IBlobServiceClient Create(string connectionString)
    {
        BlobServiceClient client = new(connectionString);
        return new AzureBlobServiceClient(client);
    }
}
