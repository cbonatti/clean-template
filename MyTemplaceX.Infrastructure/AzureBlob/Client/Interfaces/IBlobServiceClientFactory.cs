namespace MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;

/// <summary>
/// Factory for creating blob service clients. Enables testability by allowing the client to be mocked in unit tests.
/// </summary>
public interface IBlobServiceClientFactory
{
    /// <summary>
    /// Creates an <see cref="IBlobServiceClient"/> for the given connection string.
    /// </summary>
    /// <param name="connectionString">The Azure Storage connection string.</param>
    /// <returns>An <see cref="IBlobServiceClient"/> instance.</returns>
    IBlobServiceClient Create(string connectionString);
}
