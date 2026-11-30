<#
.SYNOPSIS
  Yedeğin geri yüklenebildiğini dener: yedeği AYRI bir deneme veritabanına yükler, ana tablolardaki satır sayılarını
  canlı veritabanıyla karşılaştırır ve deneme veritabanını siler. Canlı veritabanına yazmaz.
.EXAMPLE
  pwsh -File ops\yedek\geri-yukleme-dene.ps1 -Yedek "C:\BitsOtoTrade\yedek\bitsoto-20261201-030000.dump"
#>
param(
    [Parameter(Mandatory)] [string]$Yedek,
    [string]$Veritabani = 'bitsoto',
    [string]$Sunucu = 'localhost',
    [int]$Port = 5432,
    [string]$Kullanici = 'postgres',
    [string]$PgBin = ''
)
$ErrorActionPreference = 'Stop'
function Arac([string]$ad) { if ($PgBin) { Join-Path $PgBin $ad } else { $ad } }
$deneme = "${Veritabani}_geri_yukleme_deneme"
if ($deneme -eq $Veritabani) { throw 'Deneme veritabanı canlı veritabanıyla aynı olamaz.' }
function SqlCalistir([string]$db, [string]$sql) {
    $c = & (Arac 'psql') -h $Sunucu -p $Port -U $Kullanici -d $db --no-password -v ON_ERROR_STOP=1 -At -c $sql
    if ($LASTEXITCODE -ne 0) { throw "psql hatası ($db): $sql" }
    return $c
}

SqlCalistir 'postgres' "DROP DATABASE IF EXISTS $deneme" | Out-Null
SqlCalistir 'postgres' "CREATE DATABASE $deneme" | Out-Null
try {
    & (Arac 'pg_restore') -h $Sunucu -p $Port -U $Kullanici -d $deneme --no-password --exit-on-error $Yedek
    if ($LASTEXITCODE -ne 0) { throw "pg_restore çıkış kodu $LASTEXITCODE" }
    $sorgu = "SELECT string_agg(t || '=' || n, ' ' ORDER BY t) FROM (" +
        "SELECT 'hesaplar' t, count(*) n FROM hesaplar UNION ALL SELECT 'uyarilar', count(*) FROM uyarilar UNION ALL " +
        "SELECT 'islemler', count(*) FROM islemler UNION ALL SELECT 'mumlar', count(*) FROM mumlar) x"
    # Yönetici RLS'den muaftır (FORCE RLS tablo sahibini kapsar, süper kullanıcıyı değil): tam sayımlar.
    $yuklenen = SqlCalistir $deneme $sorgu
    $canli = SqlCalistir $Veritabani $sorgu
    Write-Output "Yedekteki: $yuklenen"
    Write-Output "Canlı:     $canli"
    Write-Output 'Not: yedek alındıktan sonra yazılan satırlar canlıda fazla görünebilir.'
    $rls = SqlCalistir $deneme "SELECT count(*) FROM pg_class WHERE relname IN ('hesaplar','islemler','islem_durumlari') AND relrowsecurity AND relforcerowsecurity"
    if ($rls -ne '3') { throw "Geri yüklenen veritabanında RLS eksik ($rls/3)." }
    Write-Output 'Geri yükleme başarılı; RLS politikaları yerinde.'
}
finally {
    SqlCalistir 'postgres' "DROP DATABASE IF EXISTS $deneme" | Out-Null
}
