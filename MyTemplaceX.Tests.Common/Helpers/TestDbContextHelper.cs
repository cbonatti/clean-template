using MyTemplaceX.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MyTemplaceX.Tests.Common.Helpers;

public static class TestDbContextHelper
{
    public static ApplicationDbContext CreateInMemoryContext(string? databaseName = null)
    {
        DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ApplicationDbContext(options);
    }

    public static ApplicationDbContext CreateSqliteInMemoryContext()
    {
        // SQLite em memória: manter a conexão aberta durante a vida do contexto
        SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();

        DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .EnableSensitiveDataLogging()
            .Options;

        ApplicationDbContext context = new(options);

        try
        {
            context.Database.EnsureCreated();
        }
        catch
        {
            connection.Dispose();
            throw;
        }

        return context;
    }
}
