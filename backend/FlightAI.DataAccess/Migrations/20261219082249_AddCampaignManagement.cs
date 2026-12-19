using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FlightAI.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CampaignDefinitions",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Segment = table.Column<int>(type: "integer", nullable: false),
                    Percent = table.Column<int>(type: "integer", nullable: false),
                    Condition = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Airline = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignDefinitions", x => x.Id);
                    table.CheckConstraint("CK_Campaign_Percent", "\"Percent\" BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_Campaign_Segment", "\"Segment\" BETWEEN 0 AND 3");
                });

            migrationBuilder.CreateTable(
                name: "ReservationCampaigns",
                columns: table => new
                {
                    ReservationId = table.Column<long>(type: "bigint", nullable: false),
                    CampaignId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Percent = table.Column<int>(type: "integer", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservationCampaigns", x => new { x.ReservationId, x.CampaignId });
                    table.ForeignKey(
                        name: "FK_ReservationCampaigns_Reservations_ReservationId",
                        column: x => x.ReservationId,
                        principalTable: "Reservations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "CampaignDefinitions",
                columns: new[] { "Id", "Active", "Airline", "Condition", "Name", "Percent", "Segment" },
                values: new object[,]
                {
                    { "business10", true, null, "business", "Business uçuşlarına özel indirim", 10, 2 },
                    { "direct8", true, null, "direct", "Direkt uçuşlara özel indirim", 8, 1 },
                    { "economy10", true, null, "economy", "Ekonomi uçuşlarına özel indirim", 10, 0 },
                    { "frequent8", true, null, "all", "Sık seyahat edenlere indirim", 8, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampaignDefinitions");

            migrationBuilder.DropTable(
                name: "ReservationCampaigns");
        }
    }
}
