using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EReceipts.Migrations
{
    /// <inheritdoc />
    public partial class AddOCRText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OCRText",
                table: "Receipts",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OCRText",
                table: "Receipts");
        }
    }
}
