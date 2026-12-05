using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GrKouk.Web.ERP.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSharedSupplierPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SharedSupplierPriceLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShopId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RefNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SupplierVat = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    PaidNet = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    CostNet = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    IsGift = table.Column<bool>(type: "bit", nullable: false),
                    IsOfferLinked = table.Column<bool>(type: "bit", nullable: false),
                    DocumentHasDepositLine = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SharedSupplierPriceLines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SharedSupplierPriceShops",
                columns: table => new
                {
                    ShopId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    WindowFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DepositStart = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    LineCount = table.Column<int>(type: "int", nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SharedSupplierPriceShops", x => x.ShopId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SharedSupplierPriceLines_ShopId",
                table: "SharedSupplierPriceLines",
                column: "ShopId");

            migrationBuilder.CreateIndex(
                name: "IX_SharedSupplierPriceShops_ReceivedAt",
                table: "SharedSupplierPriceShops",
                column: "ReceivedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SharedSupplierPriceLines");

            migrationBuilder.DropTable(
                name: "SharedSupplierPriceShops");
        }
    }
}
