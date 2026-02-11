using Dapper;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;

namespace MyTemplaceX.Infrastructure.Tests.Services;

public class DapperQueryExecutorTests : IDisposable
{
    private readonly TestApplicationDbContext _context;
    private readonly DapperQueryExecutor _executor;
    private readonly SqliteConnection _connection;

    public DapperQueryExecutorTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new TestApplicationDbContext(options);

        _executor = new DapperQueryExecutor(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task QueryFirstOrDefaultAsync_WithCommandDefinition_ReturnsResult()
    {
        // Arrange
        string sql = "SELECT 42 AS Value";
        CommandDefinition command = new(sql);

        // Act
        int? result = await _executor.QueryFirstOrDefaultAsync<int>(command);

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public async Task QueryFirstOrDefaultAsync_WithCommandDefinition_WhenNoResult_ReturnsDefault()
    {
        // Arrange
        string sql = "SELECT 1 AS Value WHERE 1 = 0";
        CommandDefinition command = new(sql);

        // Act
        int? result = await _executor.QueryFirstOrDefaultAsync<int>(command);

        // Assert
        // Note: With SQLite, Dapper returns default(int) = 0 when no rows are found
        result.Should().Be(0);
    }

    [Fact]
    public async Task QueryFirstOrDefaultAsync_WithSqlString_ReturnsResult()
    {
        // Arrange
        string sql = "SELECT 100 AS Value";

        // Act
        int? result = await _executor.QueryFirstOrDefaultAsync<int>(sql);

        // Assert
        result.Should().Be(100);
    }

    [Fact]
    public async Task QueryFirstOrDefaultAsync_WithSqlStringAndParameters_ReturnsResult()
    {
        // Arrange
        string sql = "SELECT @Value AS Value";
        object param = new { Value = 200 };

        // Act
        int? result = await _executor.QueryFirstOrDefaultAsync<int>(sql, param);

        // Assert
        result.Should().Be(200);
    }

    [Fact]
    public async Task QueryFirstOrDefaultAsync_WithSqlStringAndCancellationToken_RespectsCancellation()
    {
        // Arrange
        string sql = "SELECT 1 AS Value";
        CancellationTokenSource cts = new();
        cts.Cancel();

        // Act
        Func<Task> act = async () => await _executor.QueryFirstOrDefaultAsync<int>(sql, null, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task QueryAsync_WithCommandDefinition_ReturnsResults()
    {
        // Arrange
        string sql = "SELECT 1 AS Value UNION SELECT 2 UNION SELECT 3";
        CommandDefinition command = new(sql);

        // Act
        IEnumerable<int> result = await _executor.QueryAsync<int>(command);

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(new[] { 1, 2, 3 });
    }

    [Fact]
    public async Task QueryAsync_WithCommandDefinition_WhenNoResults_ReturnsEmpty()
    {
        // Arrange
        string sql = "SELECT 1 AS Value WHERE 1 = 0";
        CommandDefinition command = new(sql);

        // Act
        IEnumerable<int> result = await _executor.QueryAsync<int>(command);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task QueryAsync_WithSqlString_ReturnsResults()
    {
        // Arrange
        string sql = "SELECT 10 AS Value UNION SELECT 20 UNION SELECT 30";

        // Act
        IEnumerable<int> result = await _executor.QueryAsync<int>(sql);

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(new[] { 10, 20, 30 });
    }

    [Fact]
    public async Task QueryAsync_WithSqlStringAndParameters_ReturnsResults()
    {
        // Arrange
        string sql = "SELECT @Multiplier * 5 AS Value";
        object param = new { Multiplier = 4 };

        // Act
        IEnumerable<int> result = await _executor.QueryAsync<int>(sql, param);

        // Assert
        result.Should().HaveCount(1);
        result.First().Should().Be(20);
    }

    [Fact]
    public async Task QueryAsync_WithSqlStringAndCancellationToken_RespectsCancellation()
    {
        // Arrange
        string sql = "SELECT 1 AS Value";
        CancellationTokenSource cts = new();
        cts.Cancel();

        // Act
        Func<Task> act = async () => await _executor.QueryAsync<int>(sql, null, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task GetOpenConnectionAsync_WhenConnectionIsClosed_OpensConnection()
    {
        // Arrange
        DbConnection conn = _context.Database.GetDbConnection();
        if (conn.State == ConnectionState.Open)
        {
            await conn.CloseAsync();
        }

        // Act
        string sql = "SELECT 1 AS Value";
        int? result = await _executor.QueryFirstOrDefaultAsync<int>(sql);

        // Assert
        result.Should().Be(1);
        conn.State.Should().Be(ConnectionState.Open);
    }

    [Fact]
    public async Task GetOpenConnectionAsync_WhenConnectionIsOpen_ReusesConnection()
    {
        // Arrange
        DbConnection conn = _context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync();
        }

        // Act
        string sql = "SELECT 1 AS Value";
        int? result = await _executor.QueryFirstOrDefaultAsync<int>(sql);

        // Assert
        result.Should().Be(1);
        conn.State.Should().Be(ConnectionState.Open);
    }

    [Fact]
    public async Task QueryFirstOrDefaultAsync_WithComplexObject_ReturnsObject()
    {
        // Arrange
        string sql = "SELECT 'Test' AS Name, 42 AS Value";

        // Act
        TestResult? result = await _executor.QueryFirstOrDefaultAsync<TestResult>(sql);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Test");
        result.Value.Should().Be(42);
    }

    [Fact]
    public async Task QueryAsync_WithComplexObjects_ReturnsObjects()
    {
        // Arrange
        string sql = @"
            SELECT 'Item1' AS Name, 1 AS Value
            UNION SELECT 'Item2', 2
            UNION SELECT 'Item3', 3";

        // Act
        IEnumerable<TestResult> result = await _executor.QueryAsync<TestResult>(sql);

        // Assert
        result.Should().HaveCount(3);
        result.Select(r => r.Name).Should().Contain(["Item1", "Item2", "Item3"]);
        result.Select(r => r.Value).Should().Contain([1, 2, 3]);
    }

    private class TestResult
    {
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    private class TestApplicationDbContext : ApplicationDbContext
    {
        public TestApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }
    }
}
