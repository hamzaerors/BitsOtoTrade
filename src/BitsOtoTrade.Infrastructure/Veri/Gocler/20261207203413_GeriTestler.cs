using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class GeriTestler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "geri_testler",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    durum = table.Column<short>(type: "smallint", nullable: false),
                    paylar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    baslangic = table.Column<DateOnly>(type: "date", nullable: true),
                    bitis = table.Column<DateOnly>(type: "date", nullable: true),
                    tutar = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    alim_orani = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false),
                    olusturma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    guncelleme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    hata = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    sonuc = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_geri_testler", x => x.id);
                    table.ForeignKey(
                        name: "fk_geri_testler_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_geri_testler_kullanici_id_id",
                table: "geri_testler",
                columns: new[] { "kullanici_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ux_geri_testler_bekleyen",
                table: "geri_testler",
                column: "kullanici_id",
                unique: true,
                filter: "durum IN (0, 1)");

            // Kullanıcıya ait (PRJ-0004 T26): kullanıcı kapsamı (RLS, sahip dahil zorunlu).
            // Worker işleyeceği testleri keşif tablosundan öğrenir: yalnız kimlikler; pay, tutar ya da sonuç yok.
            // Satır kullanıcı kapsamında yazıldığı için tetikleyici RLS'yi aşmaz (aktif_demolar ile aynı desen).
            migrationBuilder.Sql("""
                ALTER TABLE geri_testler ENABLE ROW LEVEL SECURITY;
                ALTER TABLE geri_testler FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON geri_testler USING (kullanici_id = kullanici_kapsami()) WITH CHECK (kullanici_id = kullanici_kapsami());

                CREATE TABLE bekleyen_geri_testler (
                    id bigint PRIMARY KEY,
                    kullanici_id uuid NOT NULL
                );

                CREATE FUNCTION bekleyen_geri_test_izle() RETURNS trigger
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        DELETE FROM bekleyen_geri_testler WHERE id = OLD.id;
                        RETURN NULL;
                    END IF;
                    IF NEW.durum IN (0, 1) THEN
                        INSERT INTO bekleyen_geri_testler (id, kullanici_id) VALUES (NEW.id, NEW.kullanici_id) ON CONFLICT (id) DO NOTHING;
                    ELSE
                        DELETE FROM bekleyen_geri_testler WHERE id = NEW.id;
                    END IF;
                    RETURN NULL;
                END $$;

                CREATE TRIGGER bekleyen_geri_test_izle AFTER INSERT OR UPDATE OF durum OR DELETE ON geri_testler
                FOR EACH ROW EXECUTE FUNCTION bekleyen_geri_test_izle();

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT, INSERT, UPDATE, DELETE ON geri_testler TO bitsoto_uygulama;
                        GRANT USAGE, SELECT ON SEQUENCE geri_testler_id_seq TO bitsoto_uygulama;
                        GRANT SELECT ON bekleyen_geri_testler TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS bekleyen_geri_test_izle ON geri_testler; DROP FUNCTION IF EXISTS bekleyen_geri_test_izle(); DROP TABLE IF EXISTS bekleyen_geri_testler;");

            migrationBuilder.DropTable(
                name: "geri_testler");
        }
    }
}
