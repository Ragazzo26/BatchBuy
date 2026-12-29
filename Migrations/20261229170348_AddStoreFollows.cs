using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatchBuy.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreFollows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StoreFollows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FollowerUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SellerBusinessProfileId = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoreFollows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoreFollows_AspNetUsers_FollowerUserId",
                        column: x => x.FollowerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StoreFollows_BusinessProfiles_SellerBusinessProfileId",
                        column: x => x.SellerBusinessProfileId,
                        principalTable: "BusinessProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StoreFollows_FollowerUserId_SellerBusinessProfileId",
                table: "StoreFollows",
                columns: new[] { "FollowerUserId", "SellerBusinessProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StoreFollows_SellerBusinessProfileId",
                table: "StoreFollows",
                column: "SellerBusinessProfileId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StoreFollows");
        }
    }
}
