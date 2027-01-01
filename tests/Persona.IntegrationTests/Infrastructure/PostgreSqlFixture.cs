using Npgsql;
using Testcontainers.PostgreSql;

namespace Persona.IntegrationTests.Infrastructure;

/// <summary>
/// Disposable PostgreSQL server for persistence tests (Testcontainers; requires Docker). Each test creates its
/// own database so tests stay independent. Never points at a developer's real database.
/// </summary>
/// <remarks>
/// Without Docker the tests are skipped locally. CI sets <c>PERSONA_REQUIRE_DOCKER_TESTS=true</c> so a missing
/// Docker engine fails the build instead of silently skipping coverage.
/// </remarks>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    /// <summary>Matches docker-compose.yml. pgvector will require a pgvector image when P5 adds embeddings.</summary>
    public const string Image = "postgres:17";

    private PostgreSqlContainer? _container;

    public string? SkipReason { get; private set; }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _container = new PostgreSqlBuilder(Image).Build();
            await _container.StartAsync();
        }
        catch (Exception ex) when (!IsDockerRequired())
        {
            SkipReason = $"PostgreSQL integration tests need Docker ({ex.GetType().Name}: {ex.Message}).";
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    /// <summary>Creates an empty database and returns its connection string.</summary>
    public async Task<string> CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        Assert.SkipWhen(SkipReason is not null, SkipReason ?? string.Empty);

        var databaseName = $"persona_test_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(_container!.GetConnectionString()))
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        return new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = databaseName }.ConnectionString;
    }

    private static bool IsDockerRequired() =>
        string.Equals(Environment.GetEnvironmentVariable("PERSONA_REQUIRE_DOCKER_TESTS"), "true", StringComparison.OrdinalIgnoreCase);
}

[CollectionDefinition(Name)]
public sealed class PostgreSqlTestGroup : ICollectionFixture<PostgreSqlFixture>
{
    public const string Name = "PostgreSQL";
}
