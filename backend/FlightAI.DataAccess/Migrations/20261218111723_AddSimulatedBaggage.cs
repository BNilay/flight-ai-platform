using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlightAI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSimulatedBaggage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BaggageFee",
                table: "Reservations",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExtraBaggageKg",
                table: "Reservations",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaggageFee",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "ExtraBaggageKg",
                table: "Reservations");
        }
    }
}
