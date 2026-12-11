using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ConveyancingSearch.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SearchSnapshots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Provider = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    City = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Neighbourhood = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    CapturedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SnapshotEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SnapshotId = table.Column<long>(type: "bigint", nullable: false),
                    ConveyancerKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PhoneNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Rating = table.Column<int>(type: "integer", nullable: true),
                    ReviewCount = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SnapshotEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SnapshotEntries_SearchSnapshots_SnapshotId",
                        column: x => x.SnapshotId,
                        principalTable: "SearchSnapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SearchSnapshots_Provider_City_Neighbourhood_WeekStart",
                table: "SearchSnapshots",
                columns: new[] { "Provider", "City", "Neighbourhood", "WeekStart" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_SnapshotEntries_ConveyancerKey",
                table: "SnapshotEntries",
                column: "ConveyancerKey");

            migrationBuilder.CreateIndex(
                name: "IX_SnapshotEntries_SnapshotId_ConveyancerKey",
                table: "SnapshotEntries",
                columns: new[] { "SnapshotId", "ConveyancerKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SnapshotEntries");

            migrationBuilder.DropTable(
                name: "SearchSnapshots");
        }
    }
}
