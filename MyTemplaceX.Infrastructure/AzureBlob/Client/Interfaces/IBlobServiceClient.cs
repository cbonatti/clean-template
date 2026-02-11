namespace MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;

/// <summary>
/// Abstraction over Azure BlobServiceClient. Enables testability by allowing blob operations to be mocked.
/// </summary>
public interface IBlobServiceClient
{
    /// <summary>
    /// Gets a client for the specified blob container.
    /// </summary>
    /// <param name="containerName">The name of the container.</param>
    /// <returns>An <see cref="IBlobContainerClient"/> for the container.</returns>
    IBlobContainerClient GetBlobContainerClient(string containerName);
}
