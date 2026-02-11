using Azure;
using Azure.Storage.Blobs.Models;

namespace MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;

/// <summary>
/// Abstraction over Azure BlobClient. Enables testability by allowing blob upload/download/delete to be mocked.
/// </summary>
public interface IBlobClient
{
    /// <summary>
    /// Gets the URI of the blob.
    /// </summary>
    Uri Uri { get; }

    /// <summary>
    /// Uploads a stream to the blob.
    /// </summary>
    /// <param name="content">The stream to upload.</param>
    /// <param name="options">Upload options including HTTP headers.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UploadAsync(Stream content, BlobUploadOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the blob content.
    /// </summary>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>The download result including the blob content stream.</returns>
    Task<Response<BlobDownloadInfo>> DownloadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the blob if it exists.
    /// </summary>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>True if the blob was deleted; false if it did not exist.</returns>
    Task<Response<bool>> DeleteIfExistsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a read-only SAS URI (HTTPS, short-lived). Returns null if this client is not authorized with a shared key.
    /// </summary>
    Uri? GenerateReadOnlySasUri(TimeSpan validity);
}
