using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persona.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // P0 baseline: establishes the application schema and migration history only. No tables yet.
            migrationBuilder.EnsureSchema(name: "persona");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The schema also holds the EF migrations history table, so it is intentionally not dropped.
        }
    }
}
