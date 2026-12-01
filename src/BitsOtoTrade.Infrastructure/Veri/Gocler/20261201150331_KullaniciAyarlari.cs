using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class KullaniciAyarlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "kullanici_ayar_gecmisi",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    anahtar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    eski_deger = table.Column<string>(type: "jsonb", nullable: true),
                    yeni_deger = table.Column<string>(type: "jsonb", nullable: false),
                    zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kullanici_ayar_gecmisi", x => x.id);
                    table.ForeignKey(
                        name: "fk_kullanici_ayar_gecmisi_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "kullanici_ayarlari",
                columns: table => new
                {
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    anahtar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    deger = table.Column<string>(type: "jsonb", nullable: false),
                    guncelleme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kullanici_ayarlari", x => new { x.kullanici_id, x.anahtar });
                    table.ForeignKey(
                        name: "fk_kullanici_ayarlari_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kullanici_ayar_gecmisi_kullanici_id_anahtar_id",
                table: "kullanici_ayar_gecmisi",
                columns: new[] { "kullanici_id", "anahtar", "id" });

            // Kullanıcıya ait: kullanıcı kapsamı (RLS, sahip dahil zorunlu). Geçmiş yalnız eklenir (güncelleme/silme yetkisi yok).
            migrationBuilder.Sql("""
                ALTER TABLE kullanici_ayarlari ENABLE ROW LEVEL SECURITY;
                ALTER TABLE kullanici_ayarlari FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON kullanici_ayarlari USING (kullanici_id = kullanici_kapsami()) WITH CHECK (kullanici_id = kullanici_kapsami());
                ALTER TABLE kullanici_ayar_gecmisi ENABLE ROW LEVEL SECURITY;
                ALTER TABLE kullanici_ayar_gecmisi FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON kullanici_ayar_gecmisi USING (kullanici_id = kullanici_kapsami()) WITH CHECK (kullanici_id = kullanici_kapsami());
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT, INSERT, UPDATE ON kullanici_ayarlari TO bitsoto_uygulama;
                        GRANT SELECT, INSERT ON kullanici_ayar_gecmisi TO bitsoto_uygulama;
                        GRANT USAGE, SELECT ON SEQUENCE kullanici_ayar_gecmisi_id_seq TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kullanici_ayar_gecmisi");

            migrationBuilder.DropTable(
                name: "kullanici_ayarlari");
        }
    }
}
