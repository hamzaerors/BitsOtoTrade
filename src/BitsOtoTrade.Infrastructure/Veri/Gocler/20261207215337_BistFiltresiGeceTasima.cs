using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class BistFiltresiGeceTasima : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "bist_filtresi",
                table: "geri_testler",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "gece_tasima",
                table: "geri_testler",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "bist_filtresi",
                table: "demo_oturumlari",
                type: "boolean",
                nullable: true,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "gece_tasima",
                table: "demo_oturumlari",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // PRJ-0004 T28: BIST 100 filtresi (varsayılan açık: geliştirilmiş profilin yeni varsayılanı) ve gece taşıma seçimi
            // keşif tablosuna da taşınır; Worker her oturumu kendi seçimiyle işler.
            migrationBuilder.Sql("""
                ALTER TABLE aktif_demolar ADD COLUMN bist_filtresi boolean NOT NULL DEFAULT true;
                ALTER TABLE aktif_demolar ADD COLUMN gece_tasima boolean NOT NULL DEFAULT false;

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
                        INSERT INTO aktif_demolar (hesap_id, oturum_id, bitis_siniri, analiz_ufku, strateji_profili, bist_filtresi, gece_tasima)
                        VALUES (NEW.hesap_id, NEW.id, NEW.bitis_siniri, NEW.analiz_ufku, NEW.strateji_profili, NEW.bist_filtresi, NEW.gece_tasima)
                        ON CONFLICT (hesap_id) DO UPDATE SET oturum_id = EXCLUDED.oturum_id, bitis_siniri = EXCLUDED.bitis_siniri,
                            analiz_ufku = EXCLUDED.analiz_ufku, strateji_profili = EXCLUDED.strateji_profili,
                            bist_filtresi = EXCLUDED.bist_filtresi, gece_tasima = EXCLUDED.gece_tasima;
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
                        INSERT INTO aktif_demolar (hesap_id, oturum_id, bitis_siniri, analiz_ufku, strateji_profili)
                        VALUES (NEW.hesap_id, NEW.id, NEW.bitis_siniri, NEW.analiz_ufku, NEW.strateji_profili)
                        ON CONFLICT (hesap_id) DO UPDATE SET oturum_id = EXCLUDED.oturum_id, bitis_siniri = EXCLUDED.bitis_siniri,
                            analiz_ufku = EXCLUDED.analiz_ufku, strateji_profili = EXCLUDED.strateji_profili;
                    END IF;
                    RETURN NULL;
                END $$;
                ALTER TABLE aktif_demolar DROP COLUMN bist_filtresi;
                ALTER TABLE aktif_demolar DROP COLUMN gece_tasima;
                """);

            migrationBuilder.DropColumn(
                name: "bist_filtresi",
                table: "geri_testler");

            migrationBuilder.DropColumn(
                name: "gece_tasima",
                table: "geri_testler");

            migrationBuilder.DropColumn(
                name: "bist_filtresi",
                table: "demo_oturumlari");

            migrationBuilder.DropColumn(
                name: "gece_tasima",
                table: "demo_oturumlari");
        }
    }
}
