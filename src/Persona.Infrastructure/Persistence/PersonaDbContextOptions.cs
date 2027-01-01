using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Persona.Infrastructure.Persistence;

internal static class PersonaDbContextOptions
{
    /// <summary>Single place that configures the Npgsql provider for runtime, tests and design-time tooling.</summary>
    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder builder, string? connectionString)
    {
        // Without a connection string the context can still be constructed (so the app starts and reports an
        // actionable readiness failure); any attempt to query will throw.
        return string.IsNullOrWhiteSpace(connectionString)
            ? builder.UseNpgsql(ConfigureNpgsql)
            : builder.UseNpgsql(connectionString, ConfigureNpgsql);

        static void ConfigureNpgsql(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder npgsql) =>
            npgsql.MigrationsHistoryTable(PersonaDbContext.MigrationsHistoryTable, PersonaDbContext.Schema);
    }
}

/// <summary>
/// Used by <c>dotnet ef</c>. Adding migrations needs no database; commands that connect read
/// <c>ConnectionStrings__Persona</c> from the environment.
/// </summary>
internal sealed class PersonaDbContextDesignTimeFactory : IDesignTimeDbContextFactory<PersonaDbContext>
{
    public PersonaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable($"ConnectionStrings__{PersonaDbContext.ConnectionStringName}");
        var builder = new DbContextOptionsBuilder<PersonaDbContext>();
        PersonaDbContextOptions.Configure(builder, connectionString);
        return new PersonaDbContext(builder.Options);
    }
}
