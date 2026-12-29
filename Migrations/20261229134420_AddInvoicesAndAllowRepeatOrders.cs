using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatchBuy.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoicesAndAllowRepeatOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CampaignOrders_BusinessProfileId_CampaignId",
                table: "CampaignOrders");

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CampaignOrderId = table.Column<int>(type: "int", nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BuyerCompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BuyerEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BuyerPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DeliveryAddressSnapshot = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    SellerCompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SellerEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SellerPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CampaignTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProductImageUrl = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    UnitSymbol = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    OriginalUnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AppliedDiscountPercentage = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    FinalUnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentStatusSnapshot = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    OrderStatusSnapshot = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invoices_CampaignOrders_CampaignOrderId",
                        column: x => x.CampaignOrderId,
                        principalTable: "CampaignOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignOrders_BusinessProfileId_CampaignId",
                table: "CampaignOrders",
                columns: new[] { "BusinessProfileId", "CampaignId" });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CampaignOrderId",
                table: "Invoices",
                column: "CampaignOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_InvoiceNumber",
                table: "Invoices",
                column: "InvoiceNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_CampaignOrders_BusinessProfileId_CampaignId",
                table: "CampaignOrders");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignOrders_BusinessProfileId_CampaignId",
                table: "CampaignOrders",
                columns: new[] { "BusinessProfileId", "CampaignId" },
                unique: true,
                filter: "[Status] <> N'Cancelled' AND [Status] <> N'Expired'");
        }
    }
}
