using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class DemoIslem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "sistem_sahibi",
                table: "kullanicilar",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "demo_oturumlari",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    baslangic_tutari = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    baslangic = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    bitis_siniri = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    bitis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    bitis_nedeni = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sonuc_tutari = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_demo_oturumlari", x => x.id);
                    table.ForeignKey(
                        name: "fk_demo_oturumlari_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "islem_durumlari",
                columns: table => new
                {
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    oturum_id = table.Column<long>(type: "bigint", nullable: false),
                    durum = table.Column<string>(type: "jsonb", nullable: false),
                    guncelleme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_islem_durumlari", x => x.hesap_id);
                    table.ForeignKey(
                        name: "fk_islem_durumlari_demo_oturumlari_oturum_id",
                        column: x => x.oturum_id,
                        principalTable: "demo_oturumlari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_islem_durumlari_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "islemler",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    oturum_id = table.Column<long>(type: "bigint", nullable: false),
                    emir_kimligi = table.Column<Guid>(type: "uuid", nullable: false),
                    sembol = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    yon = table.Column<short>(type: "smallint", nullable: false),
                    adet = table.Column<long>(type: "bigint", nullable: false),
                    fiyat = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    komisyon = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    neden = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    uyari_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_islemler", x => x.id);
                    table.ForeignKey(
                        name: "fk_islemler_demo_oturumlari_oturum_id",
                        column: x => x.oturum_id,
                        principalTable: "demo_oturumlari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_islemler_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "para_hareketleri",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    oturum_id = table.Column<long>(type: "bigint", nullable: false),
                    tutar = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_para_hareketleri", x => x.id);
                    table.ForeignKey(
                        name: "fk_para_hareketleri_demo_oturumlari_oturum_id",
                        column: x => x.oturum_id,
                        principalTable: "demo_oturumlari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_para_hareketleri_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "risk_olaylari",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    oturum_id = table.Column<long>(type: "bigint", nullable: false),
                    zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    tur = table.Column<short>(type: "smallint", nullable: false),
                    sembol = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: true),
                    aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_risk_olaylari", x => x.id);
                    table.ForeignKey(
                        name: "fk_risk_olaylari_demo_oturumlari_oturum_id",
                        column: x => x.oturum_id,
                        principalTable: "demo_oturumlari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_risk_olaylari_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_demo_oturumlari_calisan",
                table: "demo_oturumlari",
                column: "hesap_id",
                unique: true,
                filter: "bitis IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_demo_oturumlari_hesap_id_baslangic",
                table: "demo_oturumlari",
                columns: new[] { "hesap_id", "baslangic" });

            migrationBuilder.CreateIndex(
                name: "ix_islem_durumlari_oturum_id",
                table: "islem_durumlari",
                column: "oturum_id");

            migrationBuilder.CreateIndex(
                name: "ix_islemler_hesap_id_oturum_id_zaman",
                table: "islemler",
                columns: new[] { "hesap_id", "oturum_id", "zaman" });

            migrationBuilder.CreateIndex(
                name: "ix_islemler_oturum_id",
                table: "islemler",
                column: "oturum_id");

            migrationBuilder.CreateIndex(
                name: "ix_para_hareketleri_hesap_id_zaman",
                table: "para_hareketleri",
                columns: new[] { "hesap_id", "zaman" });

            migrationBuilder.CreateIndex(
                name: "ix_para_hareketleri_oturum_id",
                table: "para_hareketleri",
                column: "oturum_id");

            migrationBuilder.CreateIndex(
                name: "ix_risk_olaylari_hesap_id_oturum_id_zaman",
                table: "risk_olaylari",
                columns: new[] { "hesap_id", "oturum_id", "zaman" });

            migrationBuilder.CreateIndex(
                name: "ix_risk_olaylari_oturum_id",
                table: "risk_olaylari",
                column: "oturum_id");

            // Hesaba ait işlem tabloları: hesap kapsamı (RLS, sahip dahil zorunlu).
            migrationBuilder.Sql("""
                ALTER TABLE demo_oturumlari ENABLE ROW LEVEL SECURITY;
                ALTER TABLE demo_oturumlari FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON demo_oturumlari USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));

                ALTER TABLE islem_durumlari ENABLE ROW LEVEL SECURITY;
                ALTER TABLE islem_durumlari FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON islem_durumlari USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));

                ALTER TABLE islemler ENABLE ROW LEVEL SECURITY;
                ALTER TABLE islemler FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON islemler USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));

                ALTER TABLE risk_olaylari ENABLE ROW LEVEL SECURITY;
                ALTER TABLE risk_olaylari FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON risk_olaylari USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));

                ALTER TABLE para_hareketleri ENABLE ROW LEVEL SECURITY;
                ALTER TABLE para_hareketleri FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON para_hareketleri USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));

                -- Çalışan Demo oturumları: arka plan servisi hangi hesapları işleyeceğini buradan öğrenir. Yalnız kimlikler ve
                -- süre sınırı; tutar ya da işlem bilgisi yok. Oturum satırı hesap kapsamında yazıldığı için tetikleyici RLS'yi aşmaz.
                CREATE TABLE aktif_demolar (
                    hesap_id uuid PRIMARY KEY,
                    oturum_id bigint NOT NULL,
                    bitis_siniri timestamp with time zone NULL
                );

                CREATE FUNCTION aktif_demo_izle() RETURNS trigger
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        DELETE FROM aktif_demolar WHERE hesap_id = OLD.hesap_id AND oturum_id = OLD.id;
                        RETURN NULL;
                    END IF;
                    IF NEW.bitis IS NOT NULL THEN
                        DELETE FROM aktif_demolar WHERE hesap_id = NEW.hesap_id AND oturum_id = NEW.id;
                    ELSE
                        INSERT INTO aktif_demolar (hesap_id, oturum_id, bitis_siniri) VALUES (NEW.hesap_id, NEW.id, NEW.bitis_siniri)
                        ON CONFLICT (hesap_id) DO UPDATE SET oturum_id = EXCLUDED.oturum_id, bitis_siniri = EXCLUDED.bitis_siniri;
                    END IF;
                    RETURN NULL;
                END $$;

                CREATE TRIGGER aktif_demo_izle AFTER INSERT OR UPDATE OF bitis, bitis_siniri OR DELETE ON demo_oturumlari
                FOR EACH ROW EXECUTE FUNCTION aktif_demo_izle();

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT ON aktif_demolar TO bitsoto_uygulama;
                        GRANT SELECT, INSERT, UPDATE ON demo_oturumlari, islem_durumlari TO bitsoto_uygulama;
                        GRANT SELECT, INSERT ON islemler, risk_olaylari, para_hareketleri TO bitsoto_uygulama;
                        GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS aktif_demo_izle ON demo_oturumlari; DROP FUNCTION IF EXISTS aktif_demo_izle(); DROP TABLE IF EXISTS aktif_demolar;");

            migrationBuilder.DropTable(
                name: "islem_durumlari");

            migrationBuilder.DropTable(
                name: "islemler");

            migrationBuilder.DropTable(
                name: "para_hareketleri");

            migrationBuilder.DropTable(
                name: "risk_olaylari");

            migrationBuilder.DropTable(
                name: "demo_oturumlari");

            migrationBuilder.DropColumn(
                name: "sistem_sahibi",
                table: "kullanicilar");
        }
    }
}
