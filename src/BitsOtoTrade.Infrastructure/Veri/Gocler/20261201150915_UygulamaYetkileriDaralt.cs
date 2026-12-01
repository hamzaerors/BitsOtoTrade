using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class UygulamaYetkileriDaralt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // En az yetki (PRJ-0004 T11 bulgusu): roller.sql'deki varsayılan yetki her yeni tabloya uygulama rolü için tam
            // yazma veriyordu; migration'lardaki "yalnız okur" / "yalnız eklenir" kararları fiilen geçersizdi.
            // - Keşif ve sayaç tabloları yalnız SECURITY DEFINER tetikleyicilerle (sahip) yazılır: uygulama yalnız okur.
            // - Ayar geçmişleri denetim izidir: uygulama yalnız ekler ve okur (değiştiremez, silemez).
            // - Bundan sonraki tablolar varsayılan yetki almaz; her migration yetkiyi açıkça verir.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        REVOKE INSERT, UPDATE, DELETE, TRUNCATE ON aktif_demolar, bildirim_abonelikleri, izlenen_paylar FROM bitsoto_uygulama;
                        REVOKE UPDATE, DELETE, TRUNCATE ON ayar_gecmisi, kullanici_ayar_gecmisi FROM bitsoto_uygulama;
                        ALTER DEFAULT PRIVILEGES IN SCHEMA public REVOKE SELECT, INSERT, UPDATE, DELETE ON TABLES FROM bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT INSERT, UPDATE, DELETE ON aktif_demolar, bildirim_abonelikleri, izlenen_paylar TO bitsoto_uygulama;
                        GRANT UPDATE, DELETE ON ayar_gecmisi, kullanici_ayar_gecmisi TO bitsoto_uygulama;
                        ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }
    }
}
