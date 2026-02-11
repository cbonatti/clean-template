using Azure.Storage.Blobs.Models;

namespace MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;

/// <summary>
/// Abstraction over Azure BlobContainerClient. Enables testability by allowing container operations to be mocked.
/// </summary>
public interface IBlobContainerClient
{
    /// <summary>
    /// Gets a client for the specified blob.
    /// </summary>
    /// <param name="blobName">The name of the blob.</param>
    /// <returns>An <see cref="IBlobClient"/> for the blob.</returns>
    IBlobClient GetBlobClient(string blobName);

    /// <summary>
    /// Creates the container if it does not already exist.
    /// </summary>
    /// <param name="publicAccessType">The level of public access allowed for the container.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task CreateIfNotExistsAsync(PublicAccessType publicAccessType = PublicAccessType.None, CancellationToken cancellationToken = default);
}
