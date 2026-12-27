using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kurdele.Web.Veri.Gocler
{
    /// <inheritdoc />
    public partial class Ilk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AdSoyad = table.Column<string>(type: "TEXT", nullable: false),
                    Eposta = table.Column<string>(type: "TEXT", nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", nullable: false),
                    SifreOzeti = table.Column<string>(type: "TEXT", nullable: false),
                    Rol = table.Column<int>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false),
                    Olusturuldu = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Personeller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Gorev = table.Column<string>(type: "TEXT", nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", nullable: false),
                    Yevmiye = table.Column<long>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Personeller", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciId = table.Column<int>(type: "INTEGER", nullable: false),
                    Metin = table.Column<string>(type: "TEXT", nullable: false),
                    Bag = table.Column<string>(type: "TEXT", nullable: false),
                    Okundu = table.Column<bool>(type: "INTEGER", nullable: false),
                    Zaman = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bildirimler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Salonlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SahipId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Slug = table.Column<string>(type: "TEXT", nullable: false),
                    Tur = table.Column<int>(type: "INTEGER", nullable: false),
                    Il = table.Column<string>(type: "TEXT", nullable: false),
                    Ilce = table.Column<string>(type: "TEXT", nullable: false),
                    Adres = table.Column<string>(type: "TEXT", nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", nullable: false),
                    Unvan = table.Column<string>(type: "TEXT", nullable: false),
                    VergiNo = table.Column<string>(type: "TEXT", nullable: false),
                    EnAzKisi = table.Column<int>(type: "INTEGER", nullable: false),
                    Kapasite = table.Column<int>(type: "INTEGER", nullable: false),
                    Olanaklar = table.Column<int>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    YoneticiNotu = table.Column<string>(type: "TEXT", nullable: false),
                    HaftaSonuFarki = table.Column<int>(type: "INTEGER", nullable: false),
                    KaporaYuzdesi = table.Column<int>(type: "INTEGER", nullable: false),
                    KesintiYuzdesi = table.Column<int>(type: "INTEGER", nullable: false),
                    OpsiyonGun = table.Column<int>(type: "INTEGER", nullable: false),
                    SahneNo = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Salonlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Salonlar_Kullanicilar_SahipId",
                        column: x => x.SahipId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ekstralar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Fiyat = table.Column<long>(type: "INTEGER", nullable: false),
                    KisiBasiMi = table.Column<bool>(type: "INTEGER", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ekstralar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ekstralar_Salonlar_SalonId",
                        column: x => x.SalonId,
                        principalTable: "Salonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Fotolar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Dosya = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fotolar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Fotolar_Salonlar_SalonId",
                        column: x => x.SalonId,
                        principalTable: "Salonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KapaliGunler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Seans = table.Column<int>(type: "INTEGER", nullable: false),
                    Neden = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KapaliGunler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KapaliGunler_Salonlar_SalonId",
                        column: x => x.SalonId,
                        principalTable: "Salonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Paketler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    KisiBasi = table.Column<long>(type: "INTEGER", nullable: false),
                    SabitUcret = table.Column<long>(type: "INTEGER", nullable: false),
                    Icerik = table.Column<string>(type: "TEXT", nullable: false),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Paketler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Paketler_Salonlar_SalonId",
                        column: x => x.SalonId,
                        principalTable: "Salonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Rezervasyonlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    CiftId = table.Column<int>(type: "INTEGER", nullable: true),
                    BirinciAd = table.Column<string>(type: "TEXT", nullable: false),
                    IkinciAd = table.Column<string>(type: "TEXT", nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", nullable: false),
                    Eposta = table.Column<string>(type: "TEXT", nullable: false),
                    Tur = table.Column<int>(type: "INTEGER", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Seans = table.Column<int>(type: "INTEGER", nullable: false),
                    KisiSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    PaketAdi = table.Column<string>(type: "TEXT", nullable: false),
                    PaketIcerigi = table.Column<string>(type: "TEXT", nullable: false),
                    Toplam = table.Column<long>(type: "INTEGER", nullable: false),
                    KesintiYuzdesi = table.Column<int>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    OpsiyonSon = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    SozlesmeTarihi = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    IptalTarihi = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    IptalKesintisi = table.Column<long>(type: "INTEGER", nullable: false),
                    IptalNedeni = table.Column<string>(type: "TEXT", nullable: false),
                    SalonNotu = table.Column<string>(type: "TEXT", nullable: false),
                    Olusturuldu = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rezervasyonlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rezervasyonlar_Kullanicilar_CiftId",
                        column: x => x.CiftId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Rezervasyonlar_Salonlar_SalonId",
                        column: x => x.SalonId,
                        principalTable: "Salonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Talepler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    CiftId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tur = table.Column<int>(type: "INTEGER", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Seans = table.Column<int>(type: "INTEGER", nullable: false),
                    KisiSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    PaketId = table.Column<int>(type: "INTEGER", nullable: false),
                    EkstraIdler = table.Column<string>(type: "TEXT", nullable: false),
                    Not = table.Column<string>(type: "TEXT", nullable: false),
                    TahminiTutar = table.Column<long>(type: "INTEGER", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    TeklifTutari = table.Column<long>(type: "INTEGER", nullable: true),
                    TeklifNotu = table.Column<string>(type: "TEXT", nullable: false),
                    TeklifGecerlilik = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: true),
                    Olusturuldu = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Talepler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Talepler_Kullanicilar_CiftId",
                        column: x => x.CiftId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Talepler_Salonlar_SalonId",
                        column: x => x.SalonId,
                        principalTable: "Salonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AkisAdimlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Saat = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    Baslik = table.Column<string>(type: "TEXT", nullable: false),
                    Sorumlu = table.Column<string>(type: "TEXT", nullable: false),
                    Tamam = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AkisAdimlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AkisAdimlari_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Gorevlendirmeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    PersonelId = table.Column<int>(type: "INTEGER", nullable: false),
                    Yevmiye = table.Column<long>(type: "INTEGER", nullable: false),
                    Odendi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gorevlendirmeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gorevlendirmeler_Personeller_PersonelId",
                        column: x => x.PersonelId,
                        principalTable: "Personeller",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Gorevlendirmeler_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Hareketler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: true),
                    Tur = table.Column<int>(type: "INTEGER", nullable: false),
                    Kategori = table.Column<string>(type: "TEXT", nullable: false),
                    Tutar = table.Column<long>(type: "INTEGER", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Yontem = table.Column<int>(type: "INTEGER", nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hareketler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Hareketler_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Masalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Tur = table.Column<int>(type: "INTEGER", nullable: false),
                    X = table.Column<int>(type: "INTEGER", nullable: false),
                    Y = table.Column<int>(type: "INTEGER", nullable: false),
                    Kapasite = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Masalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Masalar_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RezervasyonKalemi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Adet = table.Column<int>(type: "INTEGER", nullable: false),
                    BirimFiyat = table.Column<long>(type: "INTEGER", nullable: false),
                    Tutar = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RezervasyonKalemi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RezervasyonKalemi_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Taksitler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Sira = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    Vade = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Tutar = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Taksitler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Taksitler_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Yorumlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SalonId = table.Column<int>(type: "INTEGER", nullable: false),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Yazan = table.Column<string>(type: "TEXT", nullable: false),
                    Puan = table.Column<int>(type: "INTEGER", nullable: false),
                    Metin = table.Column<string>(type: "TEXT", nullable: false),
                    Cevap = table.Column<string>(type: "TEXT", nullable: false),
                    Zaman = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Yorumlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Yorumlar_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Yorumlar_Salonlar_SalonId",
                        column: x => x.SalonId,
                        principalTable: "Salonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Davetliler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RezervasyonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", nullable: false),
                    KisiSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    Taraf = table.Column<int>(type: "INTEGER", nullable: false),
                    Katilim = table.Column<int>(type: "INTEGER", nullable: false),
                    Not = table.Column<string>(type: "TEXT", nullable: false),
                    MasaId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Davetliler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Davetliler_Masalar_MasaId",
                        column: x => x.MasaId,
                        principalTable: "Masalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Davetliler_Rezervasyonlar_RezervasyonId",
                        column: x => x.RezervasyonId,
                        principalTable: "Rezervasyonlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AkisAdimlari_RezervasyonId",
                table: "AkisAdimlari",
                column: "RezervasyonId");

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_KullaniciId_Okundu",
                table: "Bildirimler",
                columns: new[] { "KullaniciId", "Okundu" });

            migrationBuilder.CreateIndex(
                name: "IX_Davetliler_MasaId",
                table: "Davetliler",
                column: "MasaId");

            migrationBuilder.CreateIndex(
                name: "IX_Davetliler_RezervasyonId",
                table: "Davetliler",
                column: "RezervasyonId");

            migrationBuilder.CreateIndex(
                name: "IX_Ekstralar_SalonId",
                table: "Ekstralar",
                column: "SalonId");

            migrationBuilder.CreateIndex(
                name: "IX_Fotolar_SalonId",
                table: "Fotolar",
                column: "SalonId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevlendirmeler_PersonelId",
                table: "Gorevlendirmeler",
                column: "PersonelId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevlendirmeler_RezervasyonId_PersonelId",
                table: "Gorevlendirmeler",
                columns: new[] { "RezervasyonId", "PersonelId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Hareketler_RezervasyonId",
                table: "Hareketler",
                column: "RezervasyonId");

            migrationBuilder.CreateIndex(
                name: "IX_Hareketler_SalonId_Tarih",
                table: "Hareketler",
                columns: new[] { "SalonId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_KapaliGunler_SalonId_Tarih_Seans",
                table: "KapaliGunler",
                columns: new[] { "SalonId", "Tarih", "Seans" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_Eposta",
                table: "Kullanicilar",
                column: "Eposta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Masalar_RezervasyonId",
                table: "Masalar",
                column: "RezervasyonId");

            migrationBuilder.CreateIndex(
                name: "IX_Paketler_SalonId",
                table: "Paketler",
                column: "SalonId");

            migrationBuilder.CreateIndex(
                name: "IX_RezervasyonKalemi_RezervasyonId",
                table: "RezervasyonKalemi",
                column: "RezervasyonId");

            migrationBuilder.CreateIndex(
                name: "IX_Rezervasyonlar_CiftId",
                table: "Rezervasyonlar",
                column: "CiftId");

            migrationBuilder.CreateIndex(
                name: "IX_TekRezervasyon",
                table: "Rezervasyonlar",
                columns: new[] { "SalonId", "Tarih", "Seans" },
                unique: true,
                filter: "\"Durum\" IN (0, 1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_Salonlar_SahipId",
                table: "Salonlar",
                column: "SahipId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Salonlar_Slug",
                table: "Salonlar",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Taksitler_RezervasyonId",
                table: "Taksitler",
                column: "RezervasyonId");

            migrationBuilder.CreateIndex(
                name: "IX_Talepler_CiftId",
                table: "Talepler",
                column: "CiftId");

            migrationBuilder.CreateIndex(
                name: "IX_Talepler_SalonId",
                table: "Talepler",
                column: "SalonId");

            migrationBuilder.CreateIndex(
                name: "IX_Yorumlar_RezervasyonId",
                table: "Yorumlar",
                column: "RezervasyonId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Yorumlar_SalonId",
                table: "Yorumlar",
                column: "SalonId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AkisAdimlari");

            migrationBuilder.DropTable(
                name: "Bildirimler");

            migrationBuilder.DropTable(
                name: "Davetliler");

            migrationBuilder.DropTable(
                name: "Ekstralar");

            migrationBuilder.DropTable(
                name: "Fotolar");

            migrationBuilder.DropTable(
                name: "Gorevlendirmeler");

            migrationBuilder.DropTable(
                name: "Hareketler");

            migrationBuilder.DropTable(
                name: "KapaliGunler");

            migrationBuilder.DropTable(
                name: "Paketler");

            migrationBuilder.DropTable(
                name: "RezervasyonKalemi");

            migrationBuilder.DropTable(
                name: "Taksitler");

            migrationBuilder.DropTable(
                name: "Talepler");

            migrationBuilder.DropTable(
                name: "Yorumlar");

            migrationBuilder.DropTable(
                name: "Masalar");

            migrationBuilder.DropTable(
                name: "Personeller");

            migrationBuilder.DropTable(
                name: "Rezervasyonlar");

            migrationBuilder.DropTable(
                name: "Salonlar");

            migrationBuilder.DropTable(
                name: "Kullanicilar");
        }
    }
}
