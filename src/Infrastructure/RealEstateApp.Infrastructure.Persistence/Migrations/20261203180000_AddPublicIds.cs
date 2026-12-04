using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RealEstateApp.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicIds : Migration
    {
        private static readonly string[] PublicIdTables =
        {
            "Properties",
            "Offers",
            "PropertyAppointments",
            "PropertyDocuments",
            "Commissions",
            "AgentVerifications",
            "LeadPipelines",
            "SubscriptionPlans"
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in PublicIdTables)
            {
                migrationBuilder.AddColumn<Guid>(
                    name: "PublicId",
                    table: table,
                    type: "uniqueidentifier",
                    nullable: true);

                migrationBuilder.Sql($"UPDATE [{table}] SET [PublicId] = NEWID() WHERE [PublicId] IS NULL;");

                migrationBuilder.AlterColumn<Guid>(
                    name: "PublicId",
                    table: table,
                    type: "uniqueidentifier",
                    nullable: false,
                    oldClrType: typeof(Guid),
                    oldType: "uniqueidentifier",
                    oldNullable: true);

                migrationBuilder.CreateIndex(
                    name: $"IX_{table}_PublicId",
                    table: table,
                    column: "PublicId",
                    unique: true);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in PublicIdTables)
            {
                migrationBuilder.DropIndex(
                    name: $"IX_{table}_PublicId",
                    table: table);

                migrationBuilder.DropColumn(
                    name: "PublicId",
                    table: table);
            }
        }
    }
}
