using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class Bildirimler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bildirim_kuyrugu",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    uyari_id = table.Column<long>(type: "bigint", nullable: false),
                    kanal = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    durum = table.Column<short>(type: "smallint", nullable: false),
                    deneme = table.Column<int>(type: "integer", nullable: false),
                    son_hata = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    olusturma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    guncelleme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bildirim_kuyrugu", x => x.id);
                    table.ForeignKey(
                        name: "fk_bildirim_kuyrugu_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_bildirim_kuyrugu_uyarilar_uyari_id",
                        column: x => x.uyari_id,
                        principalTable: "uyarilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bildirim_tercihleri",
                columns: table => new
                {
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kanal = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    acik = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bildirim_tercihleri", x => new { x.kullanici_id, x.kanal });
                    table.ForeignKey(
                        name: "fk_bildirim_tercihleri_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tarayici_abonelikleri",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    adres = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    p256dh = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    auth = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    olusturma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tarayici_abonelikleri", x => x.id);
                    table.ForeignKey(
                        name: "fk_tarayici_abonelikleri_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_bildirim_kuyrugu_kullanici_id_durum",
                table: "bildirim_kuyrugu",
                columns: new[] { "kullanici_id", "durum" });

            migrationBuilder.CreateIndex(
                name: "ix_bildirim_kuyrugu_uyari_id_kullanici_id_kanal",
                table: "bildirim_kuyrugu",
                columns: new[] { "uyari_id", "kullanici_id", "kanal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tarayici_abonelikleri_adres",
                table: "tarayici_abonelikleri",
                column: "adres",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tarayici_abonelikleri_kullanici_id",
                table: "tarayici_abonelikleri",
                column: "kullanici_id");

            // Kullanıcıya ait bildirim tabloları: kullanıcı kapsamı (RLS).
            migrationBuilder.Sql("""
                ALTER TABLE bildirim_tercihleri ENABLE ROW LEVEL SECURITY;
                ALTER TABLE bildirim_tercihleri FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON bildirim_tercihleri USING (kullanici_id = kullanici_kapsami()) WITH CHECK (kullanici_id = kullanici_kapsami());

                ALTER TABLE tarayici_abonelikleri ENABLE ROW LEVEL SECURITY;
                ALTER TABLE tarayici_abonelikleri FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON tarayici_abonelikleri USING (kullanici_id = kullanici_kapsami()) WITH CHECK (kullanici_id = kullanici_kapsami());

                ALTER TABLE bildirim_kuyrugu ENABLE ROW LEVEL SECURITY;
                ALTER TABLE bildirim_kuyrugu FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON bildirim_kuyrugu USING (kullanici_id = kullanici_kapsami()) WITH CHECK (kullanici_id = kullanici_kapsami());

                -- Payı izleyen kullanıcılar: bildirim servisi kimlere bakacağını buradan öğrenir. İzleme satırı hesap kapsamında
                -- eklendiği/silindiği için tetikleyici aynı oturum kapsamıyla hesabın kullanıcısını okuyabilir (RLS aşılmaz).
                CREATE TABLE bildirim_abonelikleri (
                    sembol varchar(6) NOT NULL,
                    kullanici_id uuid NOT NULL,
                    sayi integer NOT NULL CHECK (sayi >= 0),
                    PRIMARY KEY (sembol, kullanici_id)
                );

                CREATE FUNCTION bildirim_aboneligi_sayaci() RETURNS trigger
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                DECLARE k uuid;
                BEGIN
                    IF TG_OP IN ('DELETE', 'UPDATE') THEN
                        SELECT h.kullanici_id INTO k FROM hesaplar h WHERE h.id = OLD.hesap_id;
                        IF k IS NOT NULL THEN
                            UPDATE bildirim_abonelikleri SET sayi = sayi - 1 WHERE sembol = OLD.sembol AND kullanici_id = k;
                            DELETE FROM bildirim_abonelikleri WHERE sembol = OLD.sembol AND kullanici_id = k AND sayi <= 0;
                        END IF;
                    END IF;
                    IF TG_OP IN ('INSERT', 'UPDATE') THEN
                        SELECT h.kullanici_id INTO k FROM hesaplar h WHERE h.id = NEW.hesap_id;
                        IF k IS NULL THEN RAISE EXCEPTION 'hesap kapsamı yok: izleme satırının kullanıcısı bulunamadı'; END IF;
                        INSERT INTO bildirim_abonelikleri (sembol, kullanici_id, sayi) VALUES (NEW.sembol, k, 1)
                        ON CONFLICT (sembol, kullanici_id) DO UPDATE SET sayi = bildirim_abonelikleri.sayi + 1;
                    END IF;
                    RETURN NULL;
                END $$;

                CREATE TRIGGER bildirim_aboneligi_sayaci AFTER INSERT OR DELETE OR UPDATE OF sembol ON izleme_listesi
                FOR EACH ROW EXECUTE FUNCTION bildirim_aboneligi_sayaci();

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT ON bildirim_abonelikleri TO bitsoto_uygulama;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON bildirim_tercihleri, tarayici_abonelikleri, bildirim_kuyrugu TO bitsoto_uygulama;
                        GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS bildirim_aboneligi_sayaci ON izleme_listesi; DROP FUNCTION IF EXISTS bildirim_aboneligi_sayaci(); DROP TABLE IF EXISTS bildirim_abonelikleri;");

            migrationBuilder.DropTable(
                name: "bildirim_kuyrugu");

            migrationBuilder.DropTable(
                name: "bildirim_tercihleri");

            migrationBuilder.DropTable(
                name: "tarayici_abonelikleri");
        }
    }
}
