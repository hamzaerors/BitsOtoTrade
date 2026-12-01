<#
.SYNOPSIS
  Temel yedek (pg_basebackup) alır, pg_verifybackup ile doğrular, en yeni N temel yedeği saklar ve artık gerekmeyen eski WAL
  dosyalarını arşivden siler (PRJ-0004 T18). WAL arşivi ile birlikte zamana dönüş (PITR) sağlar. Haftada bir yeterlidir.
.DESCRIPTION
  Yönetici (postgres) bağlantısıyla çalışır; parola pgpass dosyasından okunur. Temel yedek düz klasör biçimindedir (doğrulanabilir).
.EXAMPLE
  pwsh -File ops\yedek\temel-yedek-al.ps1 -Klasor "D:\BitsOtoTrade\temel" -Arsiv "D:\BitsOtoTrade\wal" -PgBin "C:\Program Files\PostgreSQL\17\bin"
#>
param(
    [Parameter(Mandatory)] [string]$Klasor,
    [Parameter(Mandatory)] [string]$Arsiv,
    [string]$Sunucu = 'localhost', [int]$Port = 5432, [string]$Kullanici = 'postgres', [string]$PgBin = '',
    [int]$Saklanan = 2
)
$ErrorActionPreference = 'Stop'
function Arac([string]$ad) { if ($PgBin) { Join-Path $PgBin $ad } else { $ad } }
New-Item -ItemType Directory -Force -Path $Klasor | Out-Null
$gunluk = Join-Path $Klasor 'temel-yedek.log'
function Yaz([string]$m) { $s = "$(Get-Date -Format 'yyyy-MM-ddTHH:mm:ssK') $m"; Add-Content -Path $gunluk -Value $s; Write-Output $s }

$hedef = Join-Path $Klasor ("temel-{0}" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))
& (Arac 'pg_basebackup') -h $Sunucu -p $Port -U $Kullanici --no-password -D $hedef -Fp -X stream -c fast -l "bitsoto temel yedek"
if ($LASTEXITCODE) { Yaz "HATA pg_basebackup çıkış kodu $LASTEXITCODE"; exit 1 }
& (Arac 'pg_verifybackup') $hedef | Out-Null
if ($LASTEXITCODE) { Yaz "HATA temel yedek doğrulanamadı: $hedef"; exit 1 }
Yaz "Temel yedek alındı ve doğrulandı: $hedef"

# Saklama: en yeni $Saklanan temel yedek kalır; en eskisinin başladığı WAL dosyasından önceki arşiv dosyaları silinir.
$yedekler = Get-ChildItem -Path $Klasor -Directory -Filter 'temel-*' | Sort-Object Name -Descending
foreach ($e in ($yedekler | Select-Object -Skip $Saklanan)) { Remove-Item -LiteralPath $e.FullName -Recurse -Force; Yaz "Eski temel yedek silindi: $($e.Name)" }
$enEski = $yedekler | Select-Object -First $Saklanan | Select-Object -Last 1
$etiket = Get-Content (Join-Path $enEski.FullName 'backup_label') | Select-String 'START WAL LOCATION: .* \(file (\w+)\)'
if ($etiket) {
    $ilkWal = $etiket.Matches[0].Groups[1].Value
    & (Arac 'pg_archivecleanup') $Arsiv $ilkWal
    if ($LASTEXITCODE) { Yaz "UYARI arşiv temizliği başarısız"; } else { Yaz "Arşivde $ilkWal öncesi WAL dosyaları silindi" }
}
exit 0
