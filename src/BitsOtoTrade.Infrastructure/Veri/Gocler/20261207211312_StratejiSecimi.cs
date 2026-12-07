using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class StratejiSecimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<short>(
                name: "analiz_ufku",
                table: "geri_testler",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<short>(
                name: "strateji_profili",
                table: "geri_testler",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<short>(
                name: "analiz_ufku",
                table: "demo_oturumlari",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<short>(
                name: "strateji_profili",
                table: "demo_oturumlari",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            // PRJ-0004 T27: Worker her Demo oturumunu kendi analiz ufku ve strateji profiliyle işler; bunu keşif tablosundan öğrenir
            // (yalnız kimlikler, süre sınırı ve iki seçim kodu; tutar ya da işlem bilgisi yok). Tetikleyici seçimleri de taşır.
            migrationBuilder.Sql("""
                ALTER TABLE aktif_demolar ADD COLUMN analiz_ufku smallint NOT NULL DEFAULT 0;
                ALTER TABLE aktif_demolar ADD COLUMN strateji_profili smallint NOT NULL DEFAULT 0;

                CREATE OR REPLACE FUNCTION aktif_demo_izle() RETURNS trigger
                LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        DELETE FROM aktif_demolar WHERE hesap_id = OLD.hesap_id AND oturum_id = OLD.id;
                        RETURN NULL;
                    END IF;
                    IF NEW.bitis IS NOT NULL THEN
                        DELETE FROM aktif_demolar WHERE hesap_id = NEW.hesap_id AND oturum_id = NEW.id;
                    ELSE
                        INSERT INTO aktif_demolar (hesap_id, oturum_id, bitis_siniri, analiz_ufku, strateji_profili)
                        VALUES (NEW.hesap_id, NEW.id, NEW.bitis_siniri, NEW.analiz_ufku, NEW.strateji_profili)
                        ON CONFLICT (hesap_id) DO UPDATE SET oturum_id = EXCLUDED.oturum_id, bitis_siniri = EXCLUDED.bitis_siniri,
                            analiz_ufku = EXCLUDED.analiz_ufku, strateji_profili = EXCLUDED.strateji_profili;
                    END IF;
                    RETURN NULL;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION aktif_demo_izle() RETURNS trigger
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
                ALTER TABLE aktif_demolar DROP COLUMN analiz_ufku;
                ALTER TABLE aktif_demolar DROP COLUMN strateji_profili;
                """);

            migrationBuilder.DropColumn(
                name: "analiz_ufku",
                table: "geri_testler");

            migrationBuilder.DropColumn(
                name: "strateji_profili",
                table: "geri_testler");

            migrationBuilder.DropColumn(
                name: "analiz_ufku",
                table: "demo_oturumlari");

            migrationBuilder.DropColumn(
                name: "strateji_profili",
                table: "demo_oturumlari");
        }
    }
}
