using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class SistemSahipleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sistem alarmı alıcıları (PRJ-0004 T13). kullanicilar FORCE RLS'lidir (sahip dahil); arka plan servisi sistem
            // sahiplerini keşif tablosundan öğrenir: yalnız kimlik, tetikleyici kullanıcı satırı eklenirken/güncellenirken yazar
            // (satır o oturumun kapsamında olduğundan RLS aşılmaz). Mevcut sahipler ilk girişlerinde kaydolur (girişte 2FA adımı
            // güncellenir). Uygulama yalnız okur.
            migrationBuilder.Sql("""
                CREATE TABLE sistem_sahipleri (
                    kullanici_id uuid PRIMARY KEY REFERENCES kullanicilar (id) ON DELETE CASCADE
                );
                CREATE FUNCTION sistem_sahibi_izle() RETURNS trigger
                    LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                BEGIN
                    IF NEW.sistem_sahibi THEN
                        INSERT INTO sistem_sahipleri (kullanici_id) VALUES (NEW.id) ON CONFLICT DO NOTHING;
                    ELSE
                        DELETE FROM sistem_sahipleri WHERE kullanici_id = NEW.id;
                    END IF;
                    RETURN NULL;
                END $$;
                CREATE TRIGGER sistem_sahibi_izle AFTER INSERT OR UPDATE ON kullanicilar
                    FOR EACH ROW EXECUTE FUNCTION sistem_sahibi_izle();
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT ON sistem_sahipleri TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS sistem_sahibi_izle ON kullanicilar;
                DROP FUNCTION IF EXISTS sistem_sahibi_izle();
                DROP TABLE IF EXISTS sistem_sahipleri;
                """);
        }
    }
}
