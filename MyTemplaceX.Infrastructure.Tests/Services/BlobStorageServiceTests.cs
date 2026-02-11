using Azure;
using Azure.Storage.Blobs.Models;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace MyTemplaceX.Infrastructure.Tests.Services;

/// <summary>
/// Tests for BlobStorageService. Uses IBlobServiceClientFactory and a mocked blob client chain
/// so upload/download/delete operations can be unit tested without Azure Storage.
/// </summary>
public class BlobStorageServiceTests
{
    private readonly Mock<ILogger<BlobStorageService>> _mockLogger;
    private const string ValidConnectionString = "UseDevelopmentStorage=true";

    public BlobStorageServiceTests()
    {
        _mockLogger = new Mock<ILogger<BlobStorageService>>();
    }

    private static IConfiguration CreateConfiguration(string? connectionString = null, string? containerName = null)
    {
        Dictionary<string, string?> configValues = [];

        if (connectionString != null)
        {
            configValues["ConnectionStrings:AzureStorage"] = connectionString;
        }

        if (containerName != null)
        {
            configValues["AzureStorage:DefaultContainer"] = containerName;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();
    }

    /// <summary>
    /// Builds a fully mocked chain: IBlobServiceClientFactory -> IBlobServiceClient -> IBlobContainerClient -> IBlobClient
    /// with defaults for CreateIfNotExistsAsync, UploadAsync, DownloadAsync (returns a small MemoryStream),
    /// DeleteIfExistsAsync (returns Response.FromValue(true, null)), and Uri.
    /// </summary>
    private (Mock<IBlobServiceClientFactory> MockFactory, Mock<IBlobServiceClient> MockServiceClient, Mock<IBlobContainerClient> MockContainerClient, Mock<IBlobClient> MockBlobClient) CreateMockChain()
    {
        Mock<IBlobClient> mockBlobClient = new();
        Mock<IBlobContainerClient> mockContainerClient = new();
        Mock<IBlobServiceClient> mockServiceClient = new();
        Mock<IBlobServiceClientFactory> mockFactory = new();

        mockBlobClient.Setup(c => c.Uri).Returns(new Uri("https://account.blob.core.windows.net/container/blob.pdf"));
        mockBlobClient.Setup(c => c.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        mockBlobClient.Setup(c => c.DownloadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Response.FromValue(
                BlobsModelFactory.BlobDownloadInfo(content: new MemoryStream([1, 2, 3])),
                (Response)null!));
        mockBlobClient.Setup(c => c.DeleteIfExistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Response.FromValue(true, (Response)null!));
        mockBlobClient.Setup(c => c.GenerateReadOnlySasUri(It.IsAny<TimeSpan>()))
            .Returns(new Uri("https://account.blob.core.windows.net/container/blob?sv=test"));

        mockContainerClient.Setup(c => c.GetBlobClient(It.IsAny<string>())).Returns(mockBlobClient.Object);
        mockContainerClient.Setup(c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mockServiceClient.Setup(c => c.GetBlobContainerClient(It.IsAny<string>())).Returns(mockContainerClient.Object);

        mockFactory.Setup(f => f.Create(It.IsAny<string>())).Returns(mockServiceClient.Object);

        return (mockFactory, mockServiceClient, mockContainerClient, mockBlobClient);
    }

    private BlobStorageService CreateService(
        string connectionString = ValidConnectionString,
        string? containerName = null,
        Mock<IBlobServiceClientFactory>? mockFactory = null)
    {
        (Mock<IBlobServiceClientFactory> factory, _, _, _) = CreateMockChain();
        IBlobServiceClientFactory factoryToUse = (mockFactory ?? factory).Object;
        IConfiguration config = CreateConfiguration(connectionString: connectionString, containerName: containerName);
        return new BlobStorageService(config, factoryToUse, _mockLogger.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WhenConfigurationIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        Mock<IBlobServiceClientFactory> mockFactory = new();

        // Act
        Func<BlobStorageService> act = () => new BlobStorageService(null!, mockFactory.Object, _mockLogger.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("configuration");
    }

    [Fact]
    public void Constructor_WhenFactoryIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: ValidConnectionString);

        // Act
        Func<BlobStorageService> act = () => new BlobStorageService(config, null!, _mockLogger.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("blobServiceClientFactory");
    }

    [Fact]
    public void Constructor_WhenConnectionStringNotConfigured_ThrowsInvalidOperationException()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: null);
        Mock<IBlobServiceClientFactory> mockFactory = new();

        // Act
        Func<BlobStorageService> act = () => new BlobStorageService(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("AzureStorage connection string is not configured");
    }

    [Fact]
    public void Constructor_WhenConnectionStringEmpty_ThrowsInvalidOperationException()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: "");
        Mock<IBlobServiceClientFactory> mockFactory = new();

        // Act
        Func<BlobStorageService> act = () => new BlobStorageService(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("AzureStorage connection string is not configured");
    }

    [Fact]
    public void Constructor_WhenConnectionStringWhitespace_CallsFactoryAndThrowsOrSucceeds()
    {
        // Arrange - Factory returns mock; service may throw from SDK when using the connection string
        // or succeed if factory is used before any real connection. Our factory is only called with the string.
        IConfiguration config = CreateConfiguration(connectionString: "   ");
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, _) = CreateMockChain();

        // Act - With mock factory, constructor succeeds (no real BlobServiceClient created)
        BlobStorageService service = new(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        mockFactory.Verify(f => f.Create("   "), Times.Once);
    }

    [Fact]
    public void Constructor_WhenConnectionStringProvided_LogsInformation()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: ValidConnectionString);
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, _) = CreateMockChain();

        // Act
        BlobStorageService service = new(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("BlobStorageService constructor called")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public void Constructor_WhenContainerNameNotConfigured_UsesDefaultContainer()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: ValidConnectionString, containerName: null);
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, _) = CreateMockChain();

        // Act
        BlobStorageService service = new(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("DefaultContainer: documents")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public void Constructor_WhenContainerNameConfigured_UsesConfiguredContainer()
    {
        // Arrange
        string containerName = "custom-container";
        IConfiguration config = CreateConfiguration(connectionString: ValidConnectionString, containerName: containerName);
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, _) = CreateMockChain();

        // Act
        BlobStorageService service = new(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains($"DefaultContainer: {containerName}")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public void Constructor_LogsConnectionStringFound()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: ValidConnectionString);
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, _) = CreateMockChain();

        // Act
        BlobStorageService service = new(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Connection string found")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public void Constructor_WhenMissingConnectionString_LogsError()
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: null);
        Mock<IBlobServiceClientFactory> mockFactory = new();

        // Act
        try
        {
            _ = new BlobStorageService(config, mockFactory.Object, _mockLogger.Object);
        }
        catch (InvalidOperationException)
        {
            // Expected
        }

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AzureStorage connection string is not configured")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Theory]
    [InlineData("my-container")]
    [InlineData("uploads")]
    [InlineData("test-files-123")]
    public void Constructor_WhenVariousContainerNamesConfigured_UsesConfiguredContainerName(string containerName)
    {
        // Arrange
        IConfiguration config = CreateConfiguration(connectionString: ValidConnectionString, containerName: containerName);
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, _) = CreateMockChain();

        // Act
        BlobStorageService service = new(config, mockFactory.Object, _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains($"DefaultContainer: {containerName}")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    #endregion

    #region DownloadFileAsync Tests

    [Fact]
    public async Task DownloadFileAsync_WhenBlobUrlIsNull_ThrowsArgumentException()
    {
        // Arrange
        BlobStorageService service = CreateService();

        // Act
        Func<Task<Stream>> act = () => service.DownloadFileAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("Blob URL or reference cannot be null or empty*")
            .WithParameterName("blobUrlOrReference");
    }

    [Fact]
    public async Task DownloadFileAsync_WhenBlobUrlIsEmpty_ThrowsArgumentException()
    {
        // Arrange
        BlobStorageService service = CreateService();

        // Act
        Func<Task<Stream>> act = () => service.DownloadFileAsync("");

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("Blob URL or reference cannot be null or empty*")
            .WithParameterName("blobUrlOrReference");
    }

    [Fact]
    public async Task DownloadFileAsync_WhenBlobUrlIsWhitespace_ThrowsException()
    {
        // Arrange - Service checks IsNullOrEmpty then parses URI; whitespace fails URI parse
        BlobStorageService service = CreateService();

        // Act
        Func<Task<Stream>> act = () => service.DownloadFileAsync("   ");

        // Assert
        await act.Should().ThrowAsync<UriFormatException>();
    }

    [Fact]
    public async Task DownloadFileAsync_WhenBlobUrlIsInvalidUri_ThrowsUriFormatException()
    {
        // Arrange
        BlobStorageService service = CreateService();

        // Act
        Func<Task<Stream>> act = () => service.DownloadFileAsync("not-a-valid-uri");

        // Assert
        await act.Should().ThrowAsync<UriFormatException>();
    }

    [Fact]
    public async Task DownloadFileAsync_WhenSuccessful_ReturnsStreamFromMock()
    {
        // Arrange
        BlobStorageService service = CreateService();
        string blobUrl = "https://account.blob.core.windows.net/container/test.pdf";
        byte[] expectedContent = [1, 2, 3];

        // Act
        Stream result = await service.DownloadFileAsync(blobUrl);

        // Assert
        result.Should().NotBeNull();
        using (result)
        {
            using MemoryStream ms = new();
            await result.CopyToAsync(ms);
            ms.ToArray().Should().Equal(expectedContent);
        }
    }

    [Fact]
    public async Task DownloadFileAsync_WhenStorageError_LogsErrorAndRethrows()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, _, Mock<IBlobContainerClient> mockContainer, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.DownloadAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestFailedException(404, "Blob not found"));
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        string blobUrl = "https://account.blob.core.windows.net/container/test.pdf";

        // Act
        Func<Task<Stream>> act = () => service.DownloadFileAsync(blobUrl);

        // Assert
        await act.Should().ThrowAsync<RequestFailedException>();

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error downloading file from blob storage")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task DownloadFileAsync_WhenCancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.DownloadAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct => throw new OperationCanceledException());
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        string blobUrl = "https://account.blob.core.windows.net/container/test.pdf";
        CancellationTokenSource cts = new();
        cts.Cancel();

        // Act
        Func<Task<Stream>> act = () => service.DownloadFileAsync(blobUrl, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    #endregion

    #region DeleteFileAsync Tests

    [Fact]
    public async Task DeleteFileAsync_WhenBlobUrlIsNull_ReturnsFalse()
    {
        // Arrange
        BlobStorageService service = CreateService();

        // Act
        bool result = await service.DeleteFileAsync(null!);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WhenBlobUrlIsEmpty_ReturnsFalse()
    {
        // Arrange
        BlobStorageService service = CreateService();

        // Act
        bool result = await service.DeleteFileAsync("");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WhenBlobUrlIsWhitespace_ThrowsUriFormatException()
    {
        // Arrange - Service checks IsNullOrEmpty then parses URI; whitespace fails URI parse
        BlobStorageService service = CreateService();

        // Act
        Func<Task<bool>> act = () => service.DeleteFileAsync("   ");

        // Assert
        await act.Should().ThrowAsync<UriFormatException>();
    }

    [Fact]
    public async Task DeleteFileAsync_WhenBlobUrlIsInvalidUri_ThrowsUriFormatException()
    {
        // Arrange
        BlobStorageService service = CreateService();

        // Act
        Func<Task<bool>> act = () => service.DeleteFileAsync("not-a-valid-uri");

        // Assert
        await act.Should().ThrowAsync<UriFormatException>();
    }

    [Fact]
    public async Task DeleteFileAsync_WhenSuccessful_ReturnsTrueFromMock()
    {
        // Arrange
        BlobStorageService service = CreateService();
        string blobUrl = "https://account.blob.core.windows.net/container/test.pdf";

        // Act
        bool result = await service.DeleteFileAsync(blobUrl);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteFileAsync_WhenBlobDoesNotExist_ReturnsFalseFromMock()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.DeleteIfExistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Response.FromValue(false, (Response)null!));
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        string blobUrl = "https://account.blob.core.windows.net/container/nonexistent.pdf";

        // Act
        bool result = await service.DeleteFileAsync(blobUrl);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WhenStorageError_LogsErrorAndRethrows()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.DeleteIfExistsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestFailedException(500, "Storage error"));
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        string blobUrl = "https://account.blob.core.windows.net/container/test.pdf";

        // Act
        Func<Task<bool>> act = () => service.DeleteFileAsync(blobUrl);

        // Assert
        await act.Should().ThrowAsync<RequestFailedException>();

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error deleting file from blob storage")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task DeleteFileAsync_WhenCancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.DeleteIfExistsAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct => throw new OperationCanceledException());
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        string blobUrl = "https://account.blob.core.windows.net/container/test.pdf";
        CancellationTokenSource cts = new();
        cts.Cancel();

        // Act
        Func<Task<bool>> act = () => service.DeleteFileAsync(blobUrl, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Theory]
    [InlineData("http://storage.blob.core.windows.net/container/test.pdf")]
    [InlineData("http://storage.blob.core.windows.net/container/folder/file.docx")]
    [InlineData("http://storage.blob.core.windows.net/container/a-b-c-d.png")]
    public async Task DeleteFileAsync_ExtractsBlobNameFromVariousUrls_AndCallsDelete(string blobUrl)
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, Mock<IBlobServiceClient> mockService, Mock<IBlobContainerClient> mockContainer, Mock<IBlobClient> mockBlob) = CreateMockChain();
        BlobStorageService service = CreateService(mockFactory: mockFactory);

        // Act
        bool result = await service.DeleteFileAsync(blobUrl);

        // Assert
        result.Should().BeTrue();
        mockService.Verify(s => s.GetBlobContainerClient(It.IsAny<string>()), Times.Once);
        mockContainer.Verify(c => c.GetBlobClient(It.IsAny<string>()), Times.Once);
        mockBlob.Verify(b => b.DeleteIfExistsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region UploadFileAsync Tests

    [Fact]
    public async Task UploadFileAsync_WhenSuccessful_ReturnsBlobUrlFromMock()
    {
        // Arrange
        string expectedUrl = "https://account.blob.core.windows.net/container/abc123.pdf";
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.Uri).Returns(new Uri(expectedUrl));
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        using MemoryStream stream = new([1, 2, 3, 4, 5]);

        // Act
        string result = await service.UploadFileAsync(stream, "test.pdf", "application/pdf");

        // Assert
        result.Should().Be(expectedUrl);
    }

    [Fact]
    public async Task UploadFileAsync_WhenSuccessful_CallsCreateIfNotExistsAndUploadWithContentType()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, Mock<IBlobServiceClient> mockService, Mock<IBlobContainerClient> mockContainer, Mock<IBlobClient> mockBlob) = CreateMockChain();
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        using MemoryStream stream = new([1, 2, 3, 4, 5]);

        // Act
        await service.UploadFileAsync(stream, "test.pdf", "application/pdf");

        // Assert
        mockContainer.Verify(c => c.CreateIfNotExistsAsync(PublicAccessType.None, It.IsAny<CancellationToken>()), Times.Once);
        mockBlob.Verify(
            b => b.UploadAsync(
                It.IsAny<Stream>(),
                It.Is<BlobUploadOptions>(o => o.HttpHeaders != null && o.HttpHeaders.ContentType == "application/pdf"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UploadFileAsync_WhenCancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange - Container's CreateIfNotExistsAsync throws when cancellation is requested
        (Mock<IBlobServiceClientFactory> mockFactory, _, Mock<IBlobContainerClient> mockContainer, _) = CreateMockChain();
        mockContainer.Setup(c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), It.IsAny<CancellationToken>()))
            .Returns<PublicAccessType, CancellationToken>((_, _) => throw new OperationCanceledException());
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        using MemoryStream stream = new([1, 2, 3, 4, 5]);
        CancellationTokenSource cts = new();
        cts.Cancel();

        // Act
        Func<Task<string>> act = () => service.UploadFileAsync(stream, "test.pdf", "application/pdf", null, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task UploadFileAsync_LogsUploadAttempt()
    {
        // Arrange
        BlobStorageService service = CreateService();
        using MemoryStream stream = new([1, 2, 3, 4, 5]);

        // Act
        await service.UploadFileAsync(stream, "test.pdf", "application/pdf");

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("UploadFileAsync called")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Theory]
    [InlineData("test.pdf", ".pdf")]
    [InlineData("document.docx", ".docx")]
    [InlineData("image.png", ".png")]
    [InlineData("file", "")]
    [InlineData("archive.tar.gz", ".gz")]
    public async Task UploadFileAsync_PreservesFileExtensionInBlobName(string fileName, string expectedExtension)
    {
        // Arrange
        BlobStorageService service = CreateService();
        using MemoryStream stream = new([1, 2, 3]);

        // Act
        await service.UploadFileAsync(stream, fileName, "application/octet-stream");

        // Assert - Generated blob name is logged and contains extension
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Generated blob name:") &&
                                              v.ToString()!.Contains(expectedExtension)),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task UploadFileAsync_WhenStorageError_LogsErrorAndRethrows()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestFailedException(500, "Storage error"));
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        using MemoryStream stream = new([1, 2, 3, 4, 5]);

        // Act
        Func<Task<string>> act = () => service.UploadFileAsync(stream, "test.pdf", "application/pdf");

        // Assert
        await act.Should().ThrowAsync<RequestFailedException>();

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error uploading file to blob storage")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task UploadFileAsync_LogsStreamLengthInformation()
    {
        // Arrange
        BlobStorageService service = CreateService();
        byte[] content = new byte[1024];
        using MemoryStream stream = new(content);

        // Act
        await service.UploadFileAsync(stream, "test.bin", "application/octet-stream");

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("StreamLength: 1024")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    #endregion

    #region Storage Error Handling Tests

    [Fact]
    public async Task AllMethods_WhenStorageThrowsRequestFailedException_PropagateException()
    {
        // Arrange
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, Mock<IBlobClient> mockBlob) = CreateMockChain();
        mockBlob.Setup(c => c.DownloadAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestFailedException(503, "Unavailable"));
        mockBlob.Setup(c => c.DeleteIfExistsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestFailedException(503, "Unavailable"));
        mockBlob.Setup(c => c.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestFailedException(503, "Unavailable"));
        BlobStorageService service = CreateService(mockFactory: mockFactory);
        string validBlobUrl = "https://account.blob.core.windows.net/container/test.pdf";
        using MemoryStream stream = new([1, 2, 3]);

        // Act & Assert
        Func<Task> downloadAct = () => service.DownloadFileAsync(validBlobUrl);
        Func<Task> deleteAct = () => service.DeleteFileAsync(validBlobUrl);
        Func<Task> uploadAct = () => service.UploadFileAsync(stream, "test.pdf", "application/pdf");

        await downloadAct.Should().ThrowAsync<RequestFailedException>();
        await deleteAct.Should().ThrowAsync<RequestFailedException>();
        await uploadAct.Should().ThrowAsync<RequestFailedException>();
    }

    #endregion

    #region GetReadOnlySasUrlAsync Tests

    [Fact]
    public async Task GetReadOnlySasUrlAsync_WhenValidReference_ReturnsSasUri()
    {
        (Mock<IBlobServiceClientFactory> mockFactory, _, _, _) = CreateMockChain();
        BlobStorageService service = CreateService(mockFactory: mockFactory);

        string? result = await service.GetReadOnlySasUrlAsync("profile-images:abc.png", TimeSpan.FromMinutes(15));

        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("?sv=test");
    }

    [Fact]
    public async Task GetReadOnlySasUrlAsync_WhenNull_ReturnsNull()
    {
        BlobStorageService service = CreateService();

        string? result = await service.GetReadOnlySasUrlAsync(null, TimeSpan.FromMinutes(15));

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetReadOnlySasUrlAsync_WhenFullUrl_ReturnsNull()
    {
        BlobStorageService service = CreateService();

        string? result = await service.GetReadOnlySasUrlAsync("https://account.blob.core.windows.net/c/b.png", TimeSpan.FromMinutes(15));

        result.Should().BeNull();
    }

    #endregion
}
