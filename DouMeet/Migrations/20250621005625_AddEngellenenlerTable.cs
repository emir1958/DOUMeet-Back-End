using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DouMeet.Migrations
{
    /// <inheritdoc />
    public partial class AddEngellenenlerTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Engellenenler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EngelleyenKullaniciId = table.Column<int>(type: "int", nullable: false),
                    EngellenenKullaniciId = table.Column<int>(type: "int", nullable: false),
                    EngellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Engellenenler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GeciciKullanici",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdSoyad = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Bolum = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Sinif = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProfilImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Sifre = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DogrulamaKodu = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeciciKullanici", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Kanal",
                columns: table => new
                {
                    KanalID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KanalAdi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    KanalAciklamasi = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KanalTipi = table.Column<int>(type: "int", nullable: true),
                    ResimUrl = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kanal", x => x.KanalID);
                });

            migrationBuilder.CreateTable(
                name: "Kullanici",
                columns: table => new
                {
                    KullaniciID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdSoyad = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Bolum = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Sinif = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProfilImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DogrulamaKodu = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OkulNumarasi = table.Column<long>(type: "bigint", nullable: true),
                    Sifre = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HesapSilDogrulamaKodu = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SifreSifirlamaKodu = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanici", x => x.KullaniciID);
                });

            migrationBuilder.CreateTable(
                name: "Arkadaslar",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    ArkadasID = table.Column<int>(type: "int", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    EklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Arkadaslar", x => x.ID);
                    table.ForeignKey(
                        name: "FK_Arkadaslar_Kullanici_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanici",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KanalMesajlari",
                columns: table => new
                {
                    KanalMesajID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KanalId = table.Column<int>(type: "int", nullable: false),
                    GonderenId = table.Column<int>(type: "int", nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    GonderilmeZamani = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KanalMesajlari", x => x.KanalMesajID);
                    table.ForeignKey(
                        name: "FK_KanalMesajlari_Kanal_KanalId",
                        column: x => x.KanalId,
                        principalTable: "Kanal",
                        principalColumn: "KanalID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KanalMesajlari_Kullanici_GonderenId",
                        column: x => x.GonderenId,
                        principalTable: "Kullanici",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KatildigimizKanallar",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KanalID = table.Column<int>(type: "int", nullable: false),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KatildigimizKanallar", x => x.ID);
                    table.ForeignKey(
                        name: "FK_KatildigimizKanallar_Kanal_KanalID",
                        column: x => x.KanalID,
                        principalTable: "Kanal",
                        principalColumn: "KanalID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KatildigimizKanallar_Kullanici_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanici",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Mesaj",
                columns: table => new
                {
                    MesajID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Mesajimiz = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    GondericiID = table.Column<int>(type: "int", nullable: false),
                    AliciID = table.Column<int>(type: "int", nullable: false),
                    GonderilenTarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GondericiSildiMi = table.Column<bool>(type: "bit", nullable: false),
                    AliciSildiMi = table.Column<bool>(type: "bit", nullable: false),
                    HerkestenSilindiMi = table.Column<bool>(type: "bit", nullable: false),
                    KullaniciID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mesaj", x => x.MesajID);
                    table.ForeignKey(
                        name: "FK_Mesaj_Kullanici_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanici",
                        principalColumn: "KullaniciID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Arkadaslar_KullaniciID",
                table: "Arkadaslar",
                column: "KullaniciID");

            migrationBuilder.CreateIndex(
                name: "IX_KanalMesajlari_GonderenId",
                table: "KanalMesajlari",
                column: "GonderenId");

            migrationBuilder.CreateIndex(
                name: "IX_KanalMesajlari_KanalId",
                table: "KanalMesajlari",
                column: "KanalId");

            migrationBuilder.CreateIndex(
                name: "IX_KatildigimizKanallar_KanalID",
                table: "KatildigimizKanallar",
                column: "KanalID");

            migrationBuilder.CreateIndex(
                name: "IX_KatildigimizKanallar_KullaniciID",
                table: "KatildigimizKanallar",
                column: "KullaniciID");

            migrationBuilder.CreateIndex(
                name: "IX_Mesaj_KullaniciID",
                table: "Mesaj",
                column: "KullaniciID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Arkadaslar");

            migrationBuilder.DropTable(
                name: "Engellenenler");

            migrationBuilder.DropTable(
                name: "GeciciKullanici");

            migrationBuilder.DropTable(
                name: "KanalMesajlari");

            migrationBuilder.DropTable(
                name: "KatildigimizKanallar");

            migrationBuilder.DropTable(
                name: "Mesaj");

            migrationBuilder.DropTable(
                name: "Kanal");

            migrationBuilder.DropTable(
                name: "Kullanici");
        }
    }
}
