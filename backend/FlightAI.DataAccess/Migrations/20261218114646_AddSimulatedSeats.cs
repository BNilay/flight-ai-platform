using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlightAI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSimulatedSeats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SeatFee",
                table: "Reservations",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeatNumber",
                table: "Reservations",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SeatFee",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "SeatNumber",
                table: "Reservations");
        }
    }
}
