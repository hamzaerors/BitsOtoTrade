# Test veritabanını sıfırdan kurar (Windows/yerel): roller (yoksa), bitsoto_test veritabanı, şema yetkileri, migration'lar.
# Yönetici bağlantısı PGHOST/PGPORT/PGUSER (ve gerekiyorsa PGPASSWORD) ortam değişkenlerinden okunur; parola repoya yazılmaz.
# Roller yeni oluşturulursa parolasızdır: parola verin (psql -U postgres -c "\password bitsoto_uygulama").
param([string]$Veritabani = "bitsoto_test", [string]$Yapilandirma = "Debug")
$ErrorActionPreference = "Stop"
if ($Veritabani -notmatch "test") { throw "Veritabanı adı 'test' içermeli: $Veritabani" }

$roller = @'
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_sahip') THEN
        CREATE ROLE bitsoto_sahip LOGIN NOSUPERUSER NOCREATEROLE NOBYPASSRLS;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
        CREATE ROLE bitsoto_uygulama LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
    END IF;
END $$;
'@
$roller | psql -v ON_ERROR_STOP=1 -q -d postgres
if ($LASTEXITCODE) { throw "Roller oluşturulamadı." }
psql -v ON_ERROR_STOP=1 -q -d postgres -c "DROP DATABASE IF EXISTS `"$Veritabani`"" -c "CREATE DATABASE `"$Veritabani`" OWNER bitsoto_sahip ENCODING 'UTF8'" -c "GRANT CONNECT ON DATABASE `"$Veritabani`" TO bitsoto_uygulama"
if ($LASTEXITCODE) { throw "Veritabanı oluşturulamadı." }
psql -v ON_ERROR_STOP=1 -q -d $Veritabani -c "ALTER SCHEMA public OWNER TO bitsoto_sahip" -c "REVOKE CREATE ON SCHEMA public FROM PUBLIC" -c "ALTER DEFAULT PRIVILEGES FOR ROLE bitsoto_sahip IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO bitsoto_uygulama"
if ($LASTEXITCODE) { throw "Şema ayarları yapılamadı." }

$kok = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$sunucu = if ($env:PGHOST) { $env:PGHOST } else { "localhost" }
$port = if ($env:PGPORT) { $env:PGPORT } else { "5432" }
# Sahip parolası gerekiyorsa BITSOTO_SAHIP_PAROLA ortam değişkeninden eklenir (ekrana ve dosyaya yazılmaz).
$env:BITSOTO_DB = "Host=$sunucu;Port=$port;Database=$Veritabani;Username=bitsoto_sahip" + $(if ($env:BITSOTO_SAHIP_PAROLA) { ";Password=$($env:BITSOTO_SAHIP_PAROLA)" } else { "" })
dotnet ef database update -p (Join-Path $kok "src/BitsOtoTrade.Infrastructure") --configuration $Yapilandirma
if ($LASTEXITCODE) { throw "Migration uygulanamadı." }
Remove-Item Env:BITSOTO_DB
Write-Host "Test veritabanı hazır: $Veritabani"
