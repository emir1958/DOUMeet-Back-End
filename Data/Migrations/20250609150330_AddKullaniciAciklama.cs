using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Data.Migrations
{
    /// <inheritdoc />
    public partial class AddKullaniciAciklama : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
           

            migrationBuilder.AddColumn<string>(
                name: "Aciklama",
                table: "Kullanici",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AliciSildiMi",
                table: "Mesaj");

            migrationBuilder.DropColumn(
                name: "GondericiSildiMi",
                table: "Mesaj");

            migrationBuilder.DropColumn(
                name: "HerkestenSilindiMi",
                table: "Mesaj");

            migrationBuilder.DropColumn(
                name: "Aciklama",
                table: "Kullanici");
        }
    }
}
