using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class KimlikVeKullaniciKapsami : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "parola_ozeti",
                table: "kullanicilar",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "totp_onayli",
                table: "kullanicilar",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "totp_sifreli",
                table: "kullanicilar",
                type: "text",
                nullable: true);

            // Kullanıcı kapsamı: kullanıcı kendi kaydını ve hesaplarını görür. Giriş kapsamı: yalnız girişte, verilen
            // e-postanın kaydı (parola özeti ve şifreli 2FA anahtarı) okunur. Kapsam yoksa kullanıcı tablosu boş görünür.
            migrationBuilder.Sql("""
                CREATE FUNCTION kullanici_kapsami() RETURNS uuid LANGUAGE sql STABLE AS $$
                    SELECT NULLIF(current_setting('app.kullanici_kapsami', true), '')::uuid
                $$;
                CREATE FUNCTION giris_kapsami() RETURNS text LANGUAGE sql STABLE AS $$
                    SELECT NULLIF(current_setting('app.giris_kapsami', true), '')
                $$;

                ALTER TABLE kullanicilar ENABLE ROW LEVEL SECURITY;
                ALTER TABLE kullanicilar FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON kullanicilar
                    USING (id = kullanici_kapsami() OR e_posta = giris_kapsami())
                    WITH CHECK (id = kullanici_kapsami());

                DROP POLICY hesap_kapsami ON hesaplar;
                CREATE POLICY hesap_kapsami ON hesaplar
                    USING (id = ANY (hesap_kapsami()) OR kullanici_id = kullanici_kapsami())
                    WITH CHECK (id = ANY (hesap_kapsami()) OR kullanici_id = kullanici_kapsami());

                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT EXECUTE ON FUNCTION kullanici_kapsami(), giris_kapsami() TO bitsoto_uygulama;
                    END IF;
                END $$;

                -- Yeni uyarı anında API'ye bildirilir (LISTEN/NOTIFY); API de SignalR ile istemcilere iletir.
                CREATE FUNCTION uyari_bildir() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    PERFORM pg_notify('yeni_uyari', NEW.id::text);
                    RETURN NULL;
                END $$;
                CREATE TRIGGER uyari_bildir AFTER INSERT ON uyarilar FOR EACH ROW EXECUTE FUNCTION uyari_bildir();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS uyari_bildir ON uyarilar;
                DROP FUNCTION IF EXISTS uyari_bildir();
                -- Hesap politikası eski hâline döner. Kullanıcı tablosunun RLS'i bilinçli olarak geri alınmaz:
                -- geri almada da parola özetleri kapsamsız görünür olmamalı.
                DROP POLICY hesap_kapsami ON hesaplar;
                CREATE POLICY hesap_kapsami ON hesaplar USING (id = ANY (hesap_kapsami())) WITH CHECK (id = ANY (hesap_kapsami()));
                """);

            migrationBuilder.DropColumn(
                name: "parola_ozeti",
                table: "kullanicilar");

            migrationBuilder.DropColumn(
                name: "totp_onayli",
                table: "kullanicilar");

            migrationBuilder.DropColumn(
                name: "totp_sifreli",
                table: "kullanicilar");
        }
    }
}
