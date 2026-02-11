using Dapper;
using MyTemplaceX.Infrastructure.Persistence.Dapper.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Infrastructure.Persistence.Dapper;

/// <summary>
/// Default implementation of IDapperQueryExecutor that uses the EF Core DbConnection.
/// </summary>
[ExcludeFromCodeCoverage]
public class DapperQueryExecutor(ApplicationDbContext context) : IDapperQueryExecutor
{
    public async Task<T?> QueryFirstOrDefaultAsync<T>(CommandDefinition command)
    {
        DbConnection conn = await GetOpenConnectionAsync(command.CancellationToken);
        return await conn.QueryFirstOrDefaultAsync<T>(command);
    }

    public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default)
    {
        CommandDefinition command = new(sql, param, cancellationToken: cancellationToken);
        return await QueryFirstOrDefaultAsync<T>(command);
    }

    public async Task<IEnumerable<T>> QueryAsync<T>(CommandDefinition command)
    {
        DbConnection conn = await GetOpenConnectionAsync(command.CancellationToken);
        return await conn.QueryAsync<T>(command);
    }

    public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default)
    {
        CommandDefinition command = new(sql, param, cancellationToken: cancellationToken);
        return await QueryAsync<T>(command);
    }

    private async Task<DbConnection> GetOpenConnectionAsync(CancellationToken cancellationToken)
    {
        DbConnection conn = context.Database.GetDbConnection();

        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync(cancellationToken);
        }

        return conn;
    }
}