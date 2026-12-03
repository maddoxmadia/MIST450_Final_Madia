using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EventsMVC_MIST450sec01.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Events",
                columns: table => new
                {
                    EventId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EventDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuestCount = table.Column<int>(type: "int", nullable: false),
                    HasIndoorBackup = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Latitude = table.Column<double>(type: "float", nullable: true),
                    Longitude = table.Column<double>(type: "float", nullable: true),
                    ResolvedPlace = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events", x => x.EventId);
                });

            migrationBuilder.InsertData(
                table: "Events",
                columns: new[] { "EventId", "EventDate", "EventType", "GuestCount", "HasIndoorBackup", "Latitude", "Location", "Longitude", "Name", "Notes", "ResolvedPlace" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Unspecified), "Wedding", 120, false, 39.6295, "Morgantown, WV", -79.9559, "Smith-Jones Wedding", "Ceremony on the lawn at 4pm. Reception in the garden.", "Morgantown, West Virginia" },
                    { 2, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Unspecified), "Corporate Picnic", 200, true, 40.440600000000003, "Pittsburgh, PA", -79.995900000000006, "Company Holiday Picnic", "Pavilion has room for 80 people indoors.", "Pittsburgh, Pennsylvania" },
                    { 3, new DateTime(2026, 12, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), "Graduation Party", 60, false, 38.349800000000002, "Charleston, WV", -81.632599999999996, "Class Graduation Party", "Backyard party, food truck booked.", "Charleston, West Virginia" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Events");
        }
    }
}
