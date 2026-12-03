using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikRandevuSistemi.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikModelOlustur : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvcilHayvanlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HayvanAd = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HayvanTur = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HayvanIrk = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HayvanDogumTarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HayvanKg = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SahipID = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvcilHayvanlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvcilHayvanlar_AspNetUsers_SahipID",
                        column: x => x.SahipID,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Hizmetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MuayeneSure = table.Column<int>(type: "int", nullable: false),
                    Ucret = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hizmetler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KlinikCalismaSaatler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Gun = table.Column<int>(type: "int", nullable: false),
                    AcilisSaat = table.Column<TimeOnly>(type: "time", nullable: false),
                    KapanisSaat = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KlinikCalismaSaatler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvcilHayvanId = table.Column<int>(type: "int", nullable: false),
                    VeterinerHekimId = table.Column<int>(type: "int", nullable: false),
                    HizmetId = table.Column<int>(type: "int", nullable: false),
                    BaslangicZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SureDk = table.Column<int>(type: "int", nullable: false),
                    Ucret = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    MuayeneNotu = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Uzmanliklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uzmanliklar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VeterinerHekimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HekimAdSoyad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    KullaniciId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerHekimler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VeterinerHekimler_AspNetUsers_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AsiKayitlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvcilHayvanId = table.Column<int>(type: "int", nullable: false),
                    AsiAdi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AsiTarih = table.Column<DateOnly>(type: "date", nullable: false),
                    BirdahakiDozTarih = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsiKayitlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AsiKayitlar_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HekimHizmetler",
                columns: table => new
                {
                    VeterinerHekimId = table.Column<int>(type: "int", nullable: false),
                    HizmetId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HekimHizmetler", x => new { x.VeterinerHekimId, x.HizmetId });
                    table.ForeignKey(
                        name: "FK_HekimHizmetler_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HekimHizmetler_VeterinerHekimler_VeterinerHekimId",
                        column: x => x.VeterinerHekimId,
                        principalTable: "VeterinerHekimler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HekimlikUzmanlikAlanlari",
                columns: table => new
                {
                    VeterinerHekimId = table.Column<int>(type: "int", nullable: false),
                    UzmanlikId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HekimlikUzmanlikAlanlari", x => new { x.VeterinerHekimId, x.UzmanlikId });
                    table.ForeignKey(
                        name: "FK_HekimlikUzmanlikAlanlari_Uzmanliklar_UzmanlikId",
                        column: x => x.UzmanlikId,
                        principalTable: "Uzmanliklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HekimlikUzmanlikAlanlari_VeterinerHekimler_VeterinerHekimId",
                        column: x => x.VeterinerHekimId,
                        principalTable: "VeterinerHekimler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HekimMusaitlikler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VeterinerHekimId = table.Column<int>(type: "int", nullable: false),
                    Gun = table.Column<int>(type: "int", nullable: false),
                    BaslangicSaat = table.Column<TimeOnly>(type: "time", nullable: false),
                    BitisSaat = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HekimMusaitlikler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HekimMusaitlikler_VeterinerHekimler_VeterinerHekimId",
                        column: x => x.VeterinerHekimId,
                        principalTable: "VeterinerHekimler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlar_EvcilHayvanId",
                table: "AsiKayitlar",
                column: "EvcilHayvanId");

            migrationBuilder.CreateIndex(
                name: "IX_EvcilHayvanlar_SahipID",
                table: "EvcilHayvanlar",
                column: "SahipID");

            migrationBuilder.CreateIndex(
                name: "IX_HekimHizmetler_HizmetId",
                table: "HekimHizmetler",
                column: "HizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_HekimlikUzmanlikAlanlari_UzmanlikId",
                table: "HekimlikUzmanlikAlanlari",
                column: "UzmanlikId");

            migrationBuilder.CreateIndex(
                name: "IX_HekimMusaitlikler_VeterinerHekimId",
                table: "HekimMusaitlikler",
                column: "VeterinerHekimId");

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHekimler_KullaniciId",
                table: "VeterinerHekimler",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsiKayitlar");

            migrationBuilder.DropTable(
                name: "HekimHizmetler");

            migrationBuilder.DropTable(
                name: "HekimlikUzmanlikAlanlari");

            migrationBuilder.DropTable(
                name: "HekimMusaitlikler");

            migrationBuilder.DropTable(
                name: "KlinikCalismaSaatler");

            migrationBuilder.DropTable(
                name: "Randevular");

            migrationBuilder.DropTable(
                name: "EvcilHayvanlar");

            migrationBuilder.DropTable(
                name: "Hizmetler");

            migrationBuilder.DropTable(
                name: "Uzmanliklar");

            migrationBuilder.DropTable(
                name: "VeterinerHekimler");
        }
    }
}
