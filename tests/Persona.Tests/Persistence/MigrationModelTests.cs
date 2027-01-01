using Microsoft.EntityFrameworkCore;
using Persona.Infrastructure.Persistence;

namespace Persona.Tests.Persistence;

public sealed class MigrationModelTests
{
    [Fact]
    public void Model_has_no_changes_missing_from_migrations()
    {
        using var context = new PersonaDbContextDesignTimeFactory().CreateDbContext([]);

        Assert.False(
            context.Database.HasPendingModelChanges(),
            "The EF Core model differs from the latest migration. Run 'dotnet ef migrations add <Name>' (see README).");
    }

    [Fact]
    public void Baseline_migration_is_first_and_model_uses_the_persona_schema()
    {
        using var context = new PersonaDbContextDesignTimeFactory().CreateDbContext([]);

        Assert.EndsWith("_InitialBaseline", context.Database.GetMigrations().First(), StringComparison.Ordinal);
        Assert.Equal(PersonaDbContext.Schema, context.Model.GetDefaultSchema());
    }
}
