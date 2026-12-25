using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class ModulSecimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "moduller",
                table: "geri_testler",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "moduller",
                table: "demo_oturumlari",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            // PRJ-0004 T33: ekrandan seçilen modüller (ModulKodu metni; null: seçim yok, Worker ayarı geçerli) keşif tablosuna da taşınır.
            migrationBuilder.Sql("""
                ALTER TABLE aktif_demolar ADD COLUMN moduller character varying(120);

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
                        INSERT INTO aktif_demolar (hesap_id, oturum_id, bitis_siniri, analiz_ufku, strateji_profili, bist_filtresi, gece_tasima, moduller)
                        VALUES (NEW.hesap_id, NEW.id, NEW.bitis_siniri, NEW.analiz_ufku, NEW.strateji_profili, NEW.bist_filtresi, NEW.gece_tasima, NEW.moduller)
                        ON CONFLICT (hesap_id) DO UPDATE SET oturum_id = EXCLUDED.oturum_id, bitis_siniri = EXCLUDED.bitis_siniri,
                            analiz_ufku = EXCLUDED.analiz_ufku, strateji_profili = EXCLUDED.strateji_profili,
                            bist_filtresi = EXCLUDED.bist_filtresi, gece_tasima = EXCLUDED.gece_tasima, moduller = EXCLUDED.moduller;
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
                        INSERT INTO aktif_demolar (hesap_id, oturum_id, bitis_siniri, analiz_ufku, strateji_profili, bist_filtresi, gece_tasima)
                        VALUES (NEW.hesap_id, NEW.id, NEW.bitis_siniri, NEW.analiz_ufku, NEW.strateji_profili, NEW.bist_filtresi, NEW.gece_tasima)
                        ON CONFLICT (hesap_id) DO UPDATE SET oturum_id = EXCLUDED.oturum_id, bitis_siniri = EXCLUDED.bitis_siniri,
                            analiz_ufku = EXCLUDED.analiz_ufku, strateji_profili = EXCLUDED.strateji_profili,
                            bist_filtresi = EXCLUDED.bist_filtresi, gece_tasima = EXCLUDED.gece_tasima;
                    END IF;
                    RETURN NULL;
                END $$;
                ALTER TABLE aktif_demolar DROP COLUMN moduller;
                """);

            migrationBuilder.DropColumn(
                name: "moduller",
                table: "geri_testler");

            migrationBuilder.DropColumn(
                name: "moduller",
                table: "demo_oturumlari");
        }
    }
}
