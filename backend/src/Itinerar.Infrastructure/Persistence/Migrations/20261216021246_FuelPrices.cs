using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Itinerar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FuelPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CountyFuelPrices",
                columns: table => new
                {
                    FuelType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    County = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(6,3)", precision: 6, scale: 3, nullable: false),
                    StationCount = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CountyFuelPrices", x => new { x.FuelType, x.County });
                });

            migrationBuilder.CreateTable(
                name: "FuelPriceJobRuns",
                columns: table => new
                {
                    Job = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ResumeFrom = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FuelPriceJobRuns", x => x.Job);
                });

            migrationBuilder.CreateTable(
                name: "NationalFuelPrices",
                columns: table => new
                {
                    FuelType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(6,3)", precision: 6, scale: 3, nullable: false),
                    PriceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FetchedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NationalFuelPrices", x => x.FuelType);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CountyFuelPrices");

            migrationBuilder.DropTable(
                name: "FuelPriceJobRuns");

            migrationBuilder.DropTable(
                name: "NationalFuelPrices");
        }
    }
}
