using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlightAI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSyntheticPurchases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SyntheticPurchases",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    SyntheticCustomerId = table.Column<string>(type: "text", nullable: false),
                    FlightOfferId = table.Column<string>(type: "text", nullable: false),
                    PurchaseDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FlightDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OriginCity = table.Column<string>(type: "text", nullable: false),
                    DestinationCity = table.Column<string>(type: "text", nullable: false),
                    Airline = table.Column<string>(type: "text", nullable: false),
                    FlightCode = table.Column<string>(type: "text", nullable: false),
                    CabinClass = table.Column<string>(type: "text", nullable: false),
                    Stops = table.Column<string>(type: "text", nullable: false),
                    DepartureCategory = table.Column<string>(type: "text", nullable: false),
                    ArrivalCategory = table.Column<string>(type: "text", nullable: false),
                    DurationHours = table.Column<double>(type: "double precision", nullable: false),
                    PriceAtPurchase = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyntheticPurchases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SyntheticPurchases_FlightOffers_FlightOfferId",
                        column: x => x.FlightOfferId,
                        principalTable: "FlightOffers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SyntheticPurchases_SyntheticCustomers_SyntheticCustomerId",
                        column: x => x.SyntheticCustomerId,
                        principalTable: "SyntheticCustomers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SyntheticPurchases_FlightOfferId",
                table: "SyntheticPurchases",
                column: "FlightOfferId");

            migrationBuilder.CreateIndex(
                name: "IX_SyntheticPurchases_SyntheticCustomerId_PurchaseDate",
                table: "SyntheticPurchases",
                columns: new[] { "SyntheticCustomerId", "PurchaseDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SyntheticPurchases");
        }
    }
}
