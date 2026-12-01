using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class SemaSurumuOkuma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Hazırlık denetimi (PRJ-0004 T12) uygulamanın bekleyen migration olup olmadığını görmesini ister: geçmiş tablosu
            // uygulamaya yalnız okunur (migration'ı yalnız sahip uygular).
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT ON "__ef_gecmisi" TO bitsoto_uygulama;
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
                        REVOKE SELECT ON "__ef_gecmisi" FROM bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }
    }
}
