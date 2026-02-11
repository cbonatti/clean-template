using Dapper;

namespace MyTemplaceX.Infrastructure.Persistence.Dapper.Interfaces;

/// <summary>
/// Interface for executing Dapper queries against the database.
/// Enables testability by allowing queries to be mocked in unit tests.
/// </summary>
public interface IDapperQueryExecutor
{
    /// <summary>
    /// Executes a query that returns a single result or null.
    /// </summary>
    Task<T?> QueryFirstOrDefaultAsync<T>(CommandDefinition command);

    /// <summary>
    /// Executes a query that returns a single result or null using SQL string and parameters.
    /// </summary>
    Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query that returns a list of results.
    /// </summary>
    Task<IEnumerable<T>> QueryAsync<T>(CommandDefinition command);

    /// <summary>
    /// Executes a query that returns a list of results using SQL string and parameters.
    /// </summary>
    Task<IEnumerable<T>> QueryAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default);
}
