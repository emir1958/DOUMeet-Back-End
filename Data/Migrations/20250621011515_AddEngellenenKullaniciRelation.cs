using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEngellenenKullaniciRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Engellenenler_EngellenenKullaniciId",
                table: "Engellenenler",
                column: "EngellenenKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_Engellenenler_EngelleyenKullaniciId",
                table: "Engellenenler",
                column: "EngelleyenKullaniciId");

            migrationBuilder.AddForeignKey(
                name: "FK_Engellenenler_Kullanici_EngellenenKullaniciId",
                table: "Engellenenler",
                column: "EngellenenKullaniciId",
                principalTable: "Kullanici",
                principalColumn: "KullaniciID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Engellenenler_Kullanici_EngelleyenKullaniciId",
                table: "Engellenenler",
                column: "EngelleyenKullaniciId",
                principalTable: "Kullanici",
                principalColumn: "KullaniciID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Engellenenler_Kullanici_EngellenenKullaniciId",
                table: "Engellenenler");

            migrationBuilder.DropForeignKey(
                name: "FK_Engellenenler_Kullanici_EngelleyenKullaniciId",
                table: "Engellenenler");

            migrationBuilder.DropIndex(
                name: "IX_Engellenenler_EngellenenKullaniciId",
                table: "Engellenenler");

            migrationBuilder.DropIndex(
                name: "IX_Engellenenler_EngelleyenKullaniciId",
                table: "Engellenenler");
        }
    }
}
