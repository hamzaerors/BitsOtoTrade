<#
.SYNOPSIS
  Sürekli WAL arşivlemeyi açar (PRJ-0004 T18): RPO gece yedeğinin 24 saatinden en çok 5 dakikaya iner.
.DESCRIPTION
  PostgreSQL yöneticisiyle (postgres) ALTER SYSTEM ile ayarlar: wal_level=replica, archive_mode=on, archive_timeout=300 sn,
  archive_command (dosyayı arşiv klasörüne kopyalar, var olanın üzerine yazmaz). archive_mode için PostgreSQL hizmeti BİR KEZ
  yeniden başlatılmalıdır (betik söyler, kendisi başlatmaz). Parola pgpass dosyasından okunur; betiğe verilmez.
.EXAMPLE
  pwsh -File ops\yedek\wal-arsivi-ac.ps1 -Arsiv "D:\BitsOtoTrade\wal" -PgBin "C:\Program Files\PostgreSQL\17\bin"
#>
param(
    [Parameter(Mandatory)] [string]$Arsiv,
    [string]$Sunucu = 'localhost', [int]$Port = 5432, [string]$Kullanici = 'postgres', [string]$PgBin = '',
    [int]$ZamanAsimiSn = 300
)
$ErrorActionPreference = 'Stop'
function Arac([string]$ad) { if ($PgBin) { Join-Path $PgBin $ad } else { $ad } }
New-Item -ItemType Directory -Force -Path $Arsiv | Out-Null
$arsiv = (Resolve-Path $Arsiv).Path
# PostgreSQL %p (kaynak) ve %f (dosya adı) yer tutucularını kendisi doldurur. Var olan dosyanın üzerine yazılmaz (arşiv bozulmasın).
$komut = if ($IsWindows -or $env:OS -eq 'Windows_NT') {
    'if not exist "{0}\%f" copy "%p" "{0}\%f"' -f $arsiv
} else {
    "test ! -f '{0}/%f' && cp '%p' '{0}/%f'" -f $arsiv
}
$sql = @(
    "ALTER SYSTEM SET wal_level = 'replica'",
    "ALTER SYSTEM SET archive_mode = 'on'",
    "ALTER SYSTEM SET archive_timeout = '$ZamanAsimiSn'",
    "ALTER SYSTEM SET archive_command = '$($komut.Replace("'", "''"))'"
)
foreach ($s in $sql) {
    & (Arac 'psql') -h $Sunucu -p $Port -U $Kullanici -d postgres --no-password -v ON_ERROR_STOP=1 -q -c $s
    if ($LASTEXITCODE) { throw "psql hatası: $s" }
}
& (Arac 'psql') -h $Sunucu -p $Port -U $Kullanici -d postgres --no-password -q -c 'SELECT pg_reload_conf()' | Out-Null
$durum = & (Arac 'psql') -h $Sunucu -p $Port -U $Kullanici -d postgres --no-password -At -c 'SHOW archive_mode'
Write-Output "Arşiv klasörü: $arsiv"
if ($durum -ne 'on') {
    Write-Output 'archive_mode için PostgreSQL hizmetini bir kez yeniden başlatın (Windows: Restart-Service postgresql-x64-17).'
    Write-Output 'Sonra temel yedek alın: pwsh -File ops\yedek\temel-yedek-al.ps1 ...'
} else { Write-Output 'WAL arşivleme açık.' }
