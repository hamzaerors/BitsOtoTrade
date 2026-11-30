using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class AnalizServisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "servis_durumu",
                columns: table => new
                {
                    ad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    son_mum = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    son_calisma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    durum = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_servis_durumu", x => x.ad);
                });

            // İzlenen payların birleşimi. izleme_listesi zorunlu RLS altında olduğu için (sahip dahil) kapsamsız
            // okunamaz; bu yüzden tetikleyici her ekleme/çıkarmada yalnız sembol ve sayıyı ortak tabloya yazar.
            // Arka plan servisi hangi payları analiz edeceğini buradan okur; hangi hesaba ait olduğu açığa çıkmaz.
            migrationBuilder.Sql("""
                CREATE TABLE izlenen_paylar (
                    sembol varchar(6) PRIMARY KEY,
                    sayi integer NOT NULL CHECK (sayi >= 0)
                );

                CREATE FUNCTION izleme_sayaci() RETURNS trigger
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                BEGIN
                    IF TG_OP IN ('DELETE', 'UPDATE') THEN
                        UPDATE izlenen_paylar SET sayi = sayi - 1 WHERE sembol = OLD.sembol;
                        DELETE FROM izlenen_paylar WHERE sembol = OLD.sembol AND sayi <= 0;
                    END IF;
                    IF TG_OP IN ('INSERT', 'UPDATE') THEN
                        INSERT INTO izlenen_paylar (sembol, sayi) VALUES (NEW.sembol, 1)
                        ON CONFLICT (sembol) DO UPDATE SET sayi = izlenen_paylar.sayi + 1;
                    END IF;
                    RETURN NULL;
                END $$;

                CREATE TRIGGER izleme_sayaci AFTER INSERT OR DELETE OR UPDATE OF sembol ON izleme_listesi
                FOR EACH ROW EXECUTE FUNCTION izleme_sayaci();

                -- Not: tetikleyiciden önce eklenmiş izleme satırları sayılmaz. Bu migration izleme listesinin ilk sürümüyle
                -- birlikte geldiği için öyle satır yoktur; RLS'yi gevşeterek geriye dönük sayım bilinçli olarak yapılmaz.

                CREATE FUNCTION izlenen_semboller() RETURNS TABLE (sembol varchar)
                LANGUAGE sql STABLE AS $$ SELECT p.sembol FROM izlenen_paylar p ORDER BY 1 $$;

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT ON izlenen_paylar TO bitsoto_uygulama;
                        GRANT EXECUTE ON FUNCTION izlenen_semboller() TO bitsoto_uygulama;
                        GRANT SELECT, INSERT, UPDATE, DELETE ON servis_durumu TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS izlenen_semboller(); DROP TRIGGER IF EXISTS izleme_sayaci ON izleme_listesi; DROP FUNCTION IF EXISTS izleme_sayaci(); DROP TABLE IF EXISTS izlenen_paylar;");

            migrationBuilder.DropTable(
                name: "servis_durumu");
        }
    }
}
