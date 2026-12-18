using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FlightAI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationLegs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReservationLegs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReservationId = table.Column<long>(type: "bigint", nullable: false),
                    Direction = table.Column<int>(type: "integer", nullable: false),
                    DemoFlightId = table.Column<long>(type: "bigint", nullable: false),
                    Price = table.Column<decimal>(type: "numeric", nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    Airline = table.Column<string>(type: "text", nullable: false),
                    FlightCode = table.Column<string>(type: "text", nullable: false),
                    OriginCity = table.Column<string>(type: "text", nullable: false),
                    DestinationCity = table.Column<string>(type: "text", nullable: false),
                    DepartureDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DepartureCategory = table.Column<string>(type: "text", nullable: false),
                    ArrivalCategory = table.Column<string>(type: "text", nullable: false),
                    CabinClass = table.Column<string>(type: "text", nullable: false),
                    Stops = table.Column<string>(type: "text", nullable: false),
                    DurationHours = table.Column<double>(type: "double precision", nullable: false),
                    ExtraBaggageKg = table.Column<int>(type: "integer", nullable: true),
                    BaggageFee = table.Column<decimal>(type: "numeric", nullable: true),
                    SeatNumber = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    SeatFee = table.Column<decimal>(type: "numeric", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservationLegs", x => x.Id);
                    table.CheckConstraint("CK_ReservationLegs_Direction", "\"Direction\" IN (0, 1)");
                    table.ForeignKey(
                        name: "FK_ReservationLegs_DemoFlights_DemoFlightId",
                        column: x => x.DemoFlightId,
                        principalTable: "DemoFlights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReservationLegs_Reservations_ReservationId",
                        column: x => x.ReservationId,
                        principalTable: "Reservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationLegs_DemoFlightId_SeatNumber",
                table: "ReservationLegs",
                columns: new[] { "DemoFlightId", "SeatNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationLegs_ReservationId_Direction",
                table: "ReservationLegs",
                columns: new[] { "ReservationId", "Direction" },
                unique: true);

            // Keep all existing reservation snapshots as their outbound direction.
            migrationBuilder.Sql("""
                INSERT INTO "ReservationLegs" ("ReservationId", "Direction", "DemoFlightId", "Price", "Currency",
                    "Airline", "FlightCode", "OriginCity", "DestinationCity", "DepartureDate", "DepartureCategory",
                    "ArrivalCategory", "CabinClass", "Stops", "DurationHours", "ExtraBaggageKg", "BaggageFee", "SeatNumber", "SeatFee")
                SELECT "Id", 0, "DemoFlightId", "Price", "Currency", "Airline", "FlightCode", "OriginCity",
                    "DestinationCity", "DepartureDate", "DepartureCategory", "ArrivalCategory", "CabinClass", "Stops",
                    "DurationHours", "ExtraBaggageKg", "BaggageFee", "SeatNumber", "SeatFee" FROM "Reservations";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReservationLegs");
        }
    }
}
