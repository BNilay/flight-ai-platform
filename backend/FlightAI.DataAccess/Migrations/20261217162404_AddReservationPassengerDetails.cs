using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlightAI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationPassengerDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                table: "Reservations",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PassengerBirthDate",
                table: "Reservations",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PassengerFirstName",
                table: "Reservations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PassengerGender",
                table: "Reservations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PassengerLastName",
                table: "Reservations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PassengerPhone",
                table: "Reservations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactEmail",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "PassengerBirthDate",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "PassengerFirstName",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "PassengerGender",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "PassengerLastName",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "PassengerPhone",
                table: "Reservations");
        }
    }
}
