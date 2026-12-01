#!/usr/bin/env bash
# Test veritabanını sıfırdan kurar (CI ve yerel Linux): roller, bitsoto_test veritabanı, şema yetkileri, migration'lar.
# Yönetici bağlantısı PGHOST/PGPORT/PGUSER ortam değişkenlerinden okunur (CI'da parolasız 'trust' kapsayıcı).
# Parola gerekiyorsa PGPASSWORD ortam değişkeniyle verilir; bu betiğe ya da repoya yazılmaz.
set -euo pipefail
VT="${1:-bitsoto_test}"
case "$VT" in *test*) ;; *) echo "Veritabanı adı 'test' içermeli: $VT" >&2; exit 2 ;; esac

psql -v ON_ERROR_STOP=1 -q -d postgres <<SQL
DO \$\$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_sahip') THEN
        CREATE ROLE bitsoto_sahip LOGIN NOSUPERUSER NOCREATEROLE NOBYPASSRLS;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
        CREATE ROLE bitsoto_uygulama LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
    END IF;
END \$\$;
DROP DATABASE IF EXISTS "$VT";
CREATE DATABASE "$VT" OWNER bitsoto_sahip ENCODING 'UTF8';
GRANT CONNECT ON DATABASE "$VT" TO bitsoto_uygulama;
SQL

# roller.sql ile aynı şema ayarları (tablolara varsayılan yetki yok; her migration açıkça verir).
psql -v ON_ERROR_STOP=1 -q -d "$VT" <<SQL
ALTER SCHEMA public OWNER TO bitsoto_sahip;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
ALTER DEFAULT PRIVILEGES FOR ROLE bitsoto_sahip IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO bitsoto_uygulama;
SQL

KOK="$(cd "$(dirname "$0")/../.." && pwd)"
BITSOTO_DB="Host=${PGHOST:-localhost};Port=${PGPORT:-5432};Database=$VT;Username=bitsoto_sahip" \
    dotnet ef database update -p "$KOK/src/BitsOtoTrade.Infrastructure" --no-build --configuration "${YAPILANDIRMA:-Debug}"
echo "Test veritabanı hazır: $VT"
