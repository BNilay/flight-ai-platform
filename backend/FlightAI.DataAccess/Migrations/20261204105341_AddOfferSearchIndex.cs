using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlightAI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddOfferSearchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_FlightOffers_OriginCity_DestinationCity_DaysLeft",
                table: "FlightOffers",
                columns: new[] { "OriginCity", "DestinationCity", "DaysLeft" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FlightOffers_OriginCity_DestinationCity_DaysLeft",
                table: "FlightOffers");
        }
    }
}
