using Microsoft.EntityFrameworkCore;

namespace Persona.Infrastructure.Persistence;

/// <summary>
/// Persona's PostgreSQL unit of work. The P0 model is intentionally empty: the baseline migration only
/// establishes the <c>persona</c> schema and migration history. Entities arrive with the milestones that need
/// them (P1: characters, avatar assets, generation jobs). See docs/adr/0003-postgresql-ef-core-persistence.md.
/// </summary>
public sealed class PersonaDbContext(DbContextOptions<PersonaDbContext> options) : DbContext(options)
{
    public const string Schema = "persona";
    public const string ConnectionStringName = "Persona";
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        // Entity configurations (ApplyConfigurationsFromAssembly) are added with the first entity in P1.
        modelBuilder.HasDefaultSchema(Schema);
    }
}
