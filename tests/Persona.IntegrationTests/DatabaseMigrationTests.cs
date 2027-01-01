using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persona.Infrastructure.Persistence;
using Persona.IntegrationTests.Infrastructure;

namespace Persona.IntegrationTests;

[Collection(PostgreSqlTestGroup.Name)]
public sealed class DatabaseMigrationTests(PostgreSqlFixture postgres)
{
    [Fact]
    public async Task Baseline_migration_applies_to_an_empty_database_and_creates_the_persona_schema()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await postgres.CreateDatabaseAsync(cancellationToken);
        await using var factory = new PersonaWebApplicationFactory(new Dictionary<string, string?> { ["ConnectionStrings:Persona"] = connectionString });
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PersonaDbContext>();

        await db.Database.MigrateAsync(cancellationToken);

        Assert.Empty(await db.Database.GetPendingMigrationsAsync(cancellationToken));
        Assert.Contains(await db.Database.GetAppliedMigrationsAsync(cancellationToken), migration => migration.EndsWith("_InitialBaseline", StringComparison.Ordinal));
        var schemas = await db.Database
            .SqlQuery<string>($"SELECT schema_name AS \"Value\" FROM information_schema.schemata WHERE schema_name = {PersonaDbContext.Schema}")
            .ToListAsync(cancellationToken);
        Assert.Single(schemas);
    }

    [Fact]
    public async Task Readiness_fails_until_migrations_are_applied()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await postgres.CreateDatabaseAsync(cancellationToken);
        await using var factory = new PersonaWebApplicationFactory(new Dictionary<string, string?> { ["ConnectionStrings:Persona"] = connectionString });
        using var client = factory.CreateClient();

        using (var before = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), cancellationToken))
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, before.StatusCode);
            Assert.Contains("pending migration", await before.Content.ReadAsStringAsync(cancellationToken), StringComparison.Ordinal);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<PersonaDbContext>().Database.MigrateAsync(cancellationToken);
        }

        using var after = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), cancellationToken);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    [Fact]
    public async Task Applying_migrations_twice_is_a_no_op()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var connectionString = await postgres.CreateDatabaseAsync(cancellationToken);
        await using var factory = new PersonaWebApplicationFactory(new Dictionary<string, string?> { ["ConnectionStrings:Persona"] = connectionString });
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PersonaDbContext>();

        await db.Database.MigrateAsync(cancellationToken);
        var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        await db.Database.MigrateAsync(cancellationToken);

        Assert.Equal(applied, await db.Database.GetAppliedMigrationsAsync(cancellationToken));
    }
}
