using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMesajTable2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Mesaj_Kullanici_KullaniciID",
                table: "Mesaj");

            migrationBuilder.AlterColumn<int>(
                name: "KullaniciID",
                table: "Mesaj",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_Mesaj_Kullanici_KullaniciID",
                table: "Mesaj",
                column: "KullaniciID",
                principalTable: "Kullanici",
                principalColumn: "KullaniciID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Mesaj_Kullanici_KullaniciID",
                table: "Mesaj");

            migrationBuilder.AlterColumn<int>(
                name: "KullaniciID",
                table: "Mesaj",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Mesaj_Kullanici_KullaniciID",
                table: "Mesaj",
                column: "KullaniciID",
                principalTable: "Kullanici",
                principalColumn: "KullaniciID",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
