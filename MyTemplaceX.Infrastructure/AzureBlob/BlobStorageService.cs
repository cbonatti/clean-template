using Azure;
using Azure.Storage.Blobs.Models;
using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MyTemplaceX.Infrastructure.AzureBlob;

public class BlobStorageService : IBlobStorageService
{
    private readonly IBlobServiceClient _blobServiceClient;
    private readonly string _defaultContainerName;
    private readonly string? _profileImagesContainerName;
    private readonly string? _companyLogosContainerName;
    private readonly ILogger<BlobStorageService> _logger;
    private readonly HashSet<string> _initializedContainers = [];
    private readonly SemaphoreSlim _initLock = new(1, 1);

    public BlobStorageService(
        IConfiguration configuration,
        IBlobServiceClientFactory blobServiceClientFactory,
        ILogger<BlobStorageService> logger)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(blobServiceClientFactory);
        _logger = logger;

        _logger.LogInformation("BlobStorageService constructor called");

        string? connectionString = configuration.GetConnectionString("AzureStorage");
        if (string.IsNullOrEmpty(connectionString))
        {
            _logger.LogError("AzureStorage connection string is not configured");
            throw new InvalidOperationException("AzureStorage connection string is not configured");
        }

        _logger.LogInformation("BlobStorageService - Connection string found, creating BlobServiceClient");

        _blobServiceClient = blobServiceClientFactory.Create(connectionString);

        _defaultContainerName = configuration["AzureStorage:DefaultContainer"] ?? "documents";
        _profileImagesContainerName = configuration["AzureStorage:ProfileImagesContainer"];
        _companyLogosContainerName = configuration["AzureStorage:CompanyLogosContainer"];

        _logger.LogInformation("BlobStorageService - DefaultContainer: {DefaultContainer}, ProfileImagesContainer: {ProfileImages}, CompanyLogosContainer: {CompanyLogos}",
            _defaultContainerName, _profileImagesContainerName ?? "(null)", _companyLogosContainerName ?? "(null)");
    }

    /// <summary>Gets the profile images container name from config (required for avatar uploads).</summary>
    public string? ProfileImagesContainerName => _profileImagesContainerName;

    /// <summary>Gets the company logos container name from config (required for logo uploads).</summary>
    public string? CompanyLogosContainerName => _companyLogosContainerName;

    private async Task EnsureContainerInitializedAsync(string containerName)
    {
        if (_initializedContainers.Contains(containerName))
        {
            return;
        }

        await _initLock.WaitAsync();
        try
        {
            if (_initializedContainers.Contains(containerName))
            {
                return;
            }

            _logger.LogInformation("BlobStorageService - Initializing container: {ContainerName}", containerName);

            IBlobContainerClient containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            _initializedContainers.Add(containerName);
            _logger.LogInformation("BlobStorageService - Container '{ContainerName}' is ready", containerName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "BlobStorageService - Error initializing blob container '{ContainerName}': {Error}", containerName, ex.Message);
            throw;
        }
        finally
        {
            _initLock.Release();
        }
    }

    /// <summary>Parses an Azure Blob URL or blob reference (container:blobName) into container name and blob name.</summary>
    private (string containerName, string blobName) ParseBlobUrlOrReference(string blobUrlOrReference)
    {
        if (BlobReference.TryParse(blobUrlOrReference, out string containerName, out string blobName))
            return (containerName, blobName);
        Uri uri = new(blobUrlOrReference);
        string path = uri.LocalPath.TrimStart('/');
        string[] segments = path.Split('/', 2, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length >= 2)
            return (segments[0], segments[1]);
        return (_defaultContainerName, segments.Length == 1 ? segments[0] : path);
    }

    public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType, string? containerName = null, CancellationToken cancellationToken = default)
    {
        string resolvedContainer = containerName ?? _defaultContainerName;
        _logger.LogInformation("UploadFileAsync called - FileName: {FileName}, ContentType: {ContentType}, StreamLength: {StreamLength}, Container: {Container}",
            fileName, contentType, fileStream?.Length ?? 0, resolvedContainer);

        try
        {
            await EnsureContainerInitializedAsync(resolvedContainer);

            string fileExtension = Path.GetExtension(fileName);
            string blobName = $"{Guid.NewGuid()}{fileExtension}";

            _logger.LogInformation("UploadFileAsync - Generated blob name: {BlobName}", blobName);

            IBlobContainerClient containerClient = _blobServiceClient.GetBlobContainerClient(resolvedContainer);
            IBlobClient blobClient = containerClient.GetBlobClient(blobName);

            _logger.LogInformation("UploadFileAsync - Starting upload to container: {ContainerName}", resolvedContainer);

            // Upload file
            BlobUploadOptions uploadOptions = new()
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType
                }
            };

            await blobClient.UploadAsync(fileStream, uploadOptions, cancellationToken);

            bool returnReference = string.Equals(resolvedContainer, _profileImagesContainerName, StringComparison.Ordinal)
                || string.Equals(resolvedContainer, _companyLogosContainerName, StringComparison.Ordinal);
            string result = returnReference
                ? BlobReference.Format(resolvedContainer, blobName)
                : blobClient.Uri.ToString();

            _logger.LogInformation("UploadFileAsync - File uploaded successfully - BlobName: {BlobName}, Result: {Result}", blobName, returnReference ? "reference" : "url");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UploadFileAsync - Error uploading file to blob storage - FileName: {FileName}, Error: {Error}", fileName, ex.Message);
            throw;
        }
    }

    public async Task<bool> DeleteFileAsync(string blobUrlOrReference, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrEmpty(blobUrlOrReference))
            {
                return false;
            }

            (string containerName, string blobName) = ParseBlobUrlOrReference(blobUrlOrReference);

            IBlobContainerClient containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            IBlobClient blobClient = containerClient.GetBlobClient(blobName);

            Response<bool> result = await blobClient.DeleteIfExistsAsync(cancellationToken);

            _logger.LogInformation("File deleted from blob storage - Reference: {Reference}, Deleted: {Deleted}", blobUrlOrReference, result.Value);

            return result.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file from blob storage - Reference: {Reference}", blobUrlOrReference);
            throw;
        }
    }

    public async Task<Stream> DownloadFileAsync(string blobUrlOrReference, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrEmpty(blobUrlOrReference))
            {
                throw new ArgumentException("Blob URL or reference cannot be null or empty", nameof(blobUrlOrReference));
            }

            (string containerName, string blobName) = ParseBlobUrlOrReference(blobUrlOrReference);

            IBlobContainerClient containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            IBlobClient blobClient = containerClient.GetBlobClient(blobName);

            Response<BlobDownloadInfo> response = await blobClient.DownloadAsync(cancellationToken);

            _logger.LogInformation("File downloaded from blob storage - Reference: {Reference}", blobUrlOrReference);

            return response.Value.Content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading file from blob storage - Reference: {Reference}", blobUrlOrReference);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<string?> GetReadOnlySasUrlAsync(string? blobReference, TimeSpan validity, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        if (string.IsNullOrEmpty(blobReference) || !BlobReference.TryParse(blobReference, out string containerName, out string blobName))
            return null;
        try
        {
            IBlobContainerClient containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            IBlobClient blobClient = containerClient.GetBlobClient(blobName);
            Uri? sasUri = blobClient.GenerateReadOnlySasUri(validity);
            return sasUri?.AbsoluteUri;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not generate SAS for reference {Reference}", blobReference);
            return null;
        }
    }
}
