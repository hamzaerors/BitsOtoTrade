using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class Baslangic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "formasyon_tespitleri",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sembol = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    dilim = table.Column<short>(type: "smallint", nullable: false),
                    tur = table.Column<short>(type: "smallint", nullable: false),
                    tamamlanma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    guven = table.Column<decimal>(type: "numeric(6,4)", precision: 6, scale: 4, nullable: false),
                    noktalar = table.Column<string>(type: "jsonb", nullable: false),
                    hedef = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: true),
                    gecersizlik = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: true),
                    kirilan_seviye = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_formasyon_tespitleri", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kullanicilar",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    e_posta = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    olusturma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kullanicilar", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "paylar",
                columns: table => new
                {
                    sembol = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    pazar = table.Column<short>(type: "smallint", nullable: false),
                    tedbirler = table.Column<int>(type: "integer", nullable: false),
                    guncelleme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_paylar", x => x.sembol);
                });

            migrationBuilder.CreateTable(
                name: "uyarilar",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sembol = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    dilim = table.Column<short>(type: "smallint", nullable: false),
                    yon = table.Column<short>(type: "smallint", nullable: false),
                    mum_baslangici = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    gecerlilik_bitisi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    puan = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    guc = table.Column<short>(type: "smallint", nullable: false),
                    bilesenler = table.Column<string>(type: "jsonb", nullable: false),
                    tetikler = table.Column<string>(type: "jsonb", nullable: false),
                    giris = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    stop = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    ilk_hedef = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    gecikmis = table.Column<bool>(type: "boolean", nullable: false),
                    olusturma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_uyarilar", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "hesaplar",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tur = table.Column<short>(type: "smallint", nullable: false),
                    yatirim_tutari = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    olusturma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hesaplar", x => x.id);
                    table.ForeignKey(
                        name: "fk_hesaplar_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ayar_gecmisi",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    anahtar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    eski_deger = table.Column<string>(type: "jsonb", nullable: true),
                    yeni_deger = table.Column<string>(type: "jsonb", nullable: false),
                    zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ayar_gecmisi", x => x.id);
                    table.ForeignKey(
                        name: "fk_ayar_gecmisi_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ayarlar",
                columns: table => new
                {
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    anahtar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    deger = table.Column<string>(type: "jsonb", nullable: false),
                    guncelleme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ayarlar", x => new { x.hesap_id, x.anahtar });
                    table.ForeignKey(
                        name: "fk_ayarlar_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "izleme_listesi",
                columns: table => new
                {
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sembol = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    alim_orani = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    eklenme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_izleme_listesi", x => new { x.hesap_id, x.sembol });
                    table.ForeignKey(
                        name: "fk_izleme_listesi_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_ayar_gecmisi_hesap_id",
                table: "ayar_gecmisi",
                column: "hesap_id");

            migrationBuilder.CreateIndex(
                name: "ix_formasyon_tespitleri_sembol_dilim_tur_tamamlanma",
                table: "formasyon_tespitleri",
                columns: new[] { "sembol", "dilim", "tur", "tamamlanma" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hesaplar_kullanici_id",
                table: "hesaplar",
                column: "kullanici_id");

            migrationBuilder.CreateIndex(
                name: "ix_kullanicilar_e_posta",
                table: "kullanicilar",
                column: "e_posta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_uyarilar_olusturma",
                table: "uyarilar",
                column: "olusturma");

            migrationBuilder.CreateIndex(
                name: "ix_uyarilar_sembol_dilim_yon_mum_baslangici",
                table: "uyarilar",
                columns: new[] { "sembol", "dilim", "yon", "mum_baslangici" },
                unique: true);

            // Mumlar: ay bazında bölümlenmiş tablo. EF bölümleme kuramadığı için elle (database-rules: migration ile).
            migrationBuilder.Sql("""
                CREATE TABLE mumlar (
                    sembol varchar(6) NOT NULL,
                    dilim smallint NOT NULL,
                    baslangic timestamptz NOT NULL,
                    acilis numeric(20,6) NOT NULL,
                    en_yuksek numeric(20,6) NOT NULL,
                    en_dusuk numeric(20,6) NOT NULL,
                    kapanis numeric(20,6) NOT NULL,
                    hacim bigint NOT NULL,
                    duzeltilmis boolean NOT NULL,
                    CONSTRAINT pk_mumlar PRIMARY KEY (sembol, dilim, baslangic)
                ) PARTITION BY RANGE (baslangic);

                -- Bir ayın bölümünü (UTC ay sınırlarıyla) yoksa açar. Uygulama kullanıcısı tablo açamaz; bu yüzden
                -- fonksiyon sahibin yetkisiyle çalışır (SECURITY DEFINER) ve yalnız bu işi yapar.
                CREATE FUNCTION mum_bolumu_hazirla(ay date) RETURNS void
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                DECLARE
                    bas date := date_trunc('month', ay)::date;
                    ad text := format('mumlar_%s', to_char(bas, 'YYYY_MM'));
                BEGIN
                    IF to_regclass(ad) IS NULL THEN
                        EXECUTE format('CREATE TABLE %I PARTITION OF mumlar FOR VALUES FROM (%L) TO (%L)',
                            ad, bas::timestamp AT TIME ZONE 'UTC', (bas + interval '1 month')::timestamp AT TIME ZONE 'UTC');
                    END IF;
                END $$;

                -- Saklama süresi dolan ayın bölümünü kaldırır (veri saklama, T18).
                CREATE FUNCTION mum_bolumu_kaldir(ay date) RETURNS void
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                DECLARE ad text := format('mumlar_%s', to_char(date_trunc('month', ay), 'YYYY_MM'));
                BEGIN
                    IF to_regclass(ad) IS NOT NULL THEN EXECUTE format('DROP TABLE %I', ad); END IF;
                END $$;
                """);

            // Hesap kapsamı ve satır düzeyinde güvenlik (N-06). Kapsam bağlantı açılışında app.hesap_kapsami
            // oturum ayarıyla verilir; ayar yoksa ya da boşsa hiçbir hesap satırı görünmez.
            migrationBuilder.Sql("""
                CREATE FUNCTION hesap_kapsami() RETURNS uuid[] LANGUAGE sql STABLE AS $$
                    SELECT COALESCE(string_to_array(NULLIF(current_setting('app.hesap_kapsami', true), ''), ',')::uuid[], '{}'::uuid[])
                $$;

                ALTER TABLE hesaplar ENABLE ROW LEVEL SECURITY;
                ALTER TABLE hesaplar FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON hesaplar USING (id = ANY (hesap_kapsami())) WITH CHECK (id = ANY (hesap_kapsami()));

                ALTER TABLE izleme_listesi ENABLE ROW LEVEL SECURITY;
                ALTER TABLE izleme_listesi FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON izleme_listesi USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));

                ALTER TABLE ayarlar ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ayarlar FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON ayarlar USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));

                ALTER TABLE ayar_gecmisi ENABLE ROW LEVEL SECURITY;
                ALTER TABLE ayar_gecmisi FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON ayar_gecmisi USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));
                """);

            // Kısıtlı uygulama kullanıcısı (Kurulum/roller.sql ile açılır) varsa yetkilerini ver.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT USAGE ON SCHEMA public TO bitsoto_uygulama;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO bitsoto_uygulama;
                        GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO bitsoto_uygulama;
                        GRANT EXECUTE ON FUNCTION mum_bolumu_hazirla(date), hesap_kapsami() TO bitsoto_uygulama;
                        REVOKE ALL ON TABLE "__ef_gecmisi" FROM bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS mum_bolumu_kaldir(date);
                DROP FUNCTION IF EXISTS mum_bolumu_hazirla(date);
                DROP TABLE IF EXISTS mumlar;
                DROP POLICY IF EXISTS hesap_kapsami ON hesaplar;
                DROP POLICY IF EXISTS hesap_kapsami ON izleme_listesi;
                DROP POLICY IF EXISTS hesap_kapsami ON ayarlar;
                DROP POLICY IF EXISTS hesap_kapsami ON ayar_gecmisi;
                """);

            migrationBuilder.DropTable(
                name: "ayar_gecmisi");

            migrationBuilder.DropTable(
                name: "ayarlar");

            migrationBuilder.DropTable(
                name: "formasyon_tespitleri");

            migrationBuilder.DropTable(
                name: "izleme_listesi");

            migrationBuilder.DropTable(
                name: "paylar");

            migrationBuilder.DropTable(
                name: "uyarilar");

            migrationBuilder.DropTable(
                name: "hesaplar");

            migrationBuilder.DropTable(
                name: "kullanicilar");

            migrationBuilder.Sql("DROP FUNCTION IF EXISTS hesap_kapsami();");
        }
    }
}
