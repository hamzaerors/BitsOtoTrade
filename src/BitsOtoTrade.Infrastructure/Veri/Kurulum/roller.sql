-- BitsOtoTrade veritabanı ve rolleri. PostgreSQL yöneticisiyle (postgres) BİR KEZ çalıştırılır:
--
--   psql -U postgres -f roller.sql
--
-- Roller parolasız açılır; parolaları psql'de \password ile siz verirsiniz (dosyaya ve komut geçmişine yazılmaz):
--   psql -U postgres -c "\password bitsoto_sahip"
--   psql -U postgres -c "\password bitsoto_uygulama"
--
-- bitsoto_sahip    : tabloların sahibi; migration'ları uygular. Superuser değil.
-- bitsoto_uygulama : API, Worker ve testlerin bağlandığı kısıtlı kullanıcı. Superuser değil, RLS'yi aşamaz.

CREATE ROLE bitsoto_sahip LOGIN NOSUPERUSER NOCREATEROLE NOBYPASSRLS;
CREATE ROLE bitsoto_uygulama LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE DATABASE bitsoto OWNER bitsoto_sahip ENCODING 'UTF8';

\connect bitsoto
ALTER SCHEMA public OWNER TO bitsoto_sahip;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
-- Sahip sonradan tablo açtığında (yeni migration) uygulama kullanıcısı da yetki alsın.
ALTER DEFAULT PRIVILEGES FOR ROLE bitsoto_sahip IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO bitsoto_uygulama;
ALTER DEFAULT PRIVILEGES FOR ROLE bitsoto_sahip IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO bitsoto_uygulama;
