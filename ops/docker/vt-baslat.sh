#!/bin/sh
# PostgreSQL kapsayıcısı ilk açılışta bir kez çalıştırır (docker-entrypoint-initdb.d): roller ve veritabanı (roller.sql ile aynı).
# Parolalar ortam değişkeninden gelir (.env, repoda değil); psql değişkeni olarak geçirilir, komut satırına ya da loga yazılmaz.
set -eu
for degisken in BITSOTO_SAHIP_PAROLASI BITSOTO_UYGULAMA_PAROLASI; do
    eval "deger=\${$degisken-}"
    [ -n "$deger" ] || { echo "$degisken gerekli (ops/docker/.env)" >&2; exit 1; }
done
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
     -v sahip="$BITSOTO_SAHIP_PAROLASI" -v uygulama="$BITSOTO_UYGULAMA_PAROLASI" <<'SQL'
SELECT format('CREATE ROLE bitsoto_sahip LOGIN NOSUPERUSER NOCREATEROLE NOBYPASSRLS PASSWORD %L', :'sahip') \gexec
SELECT format('CREATE ROLE bitsoto_uygulama LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS PASSWORD %L', :'uygulama') \gexec
CREATE DATABASE bitsoto OWNER bitsoto_sahip ENCODING 'UTF8';
\connect bitsoto
ALTER SCHEMA public OWNER TO bitsoto_sahip;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
ALTER DEFAULT PRIVILEGES FOR ROLE bitsoto_sahip IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO bitsoto_uygulama;
SQL
