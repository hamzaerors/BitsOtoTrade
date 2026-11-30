<#
.SYNOPSIS
  BitsOtoTrade gece yedeği: pg_dump (özel biçim), doğrulama, son 14 yedeği saklama.
.DESCRIPTION
  Tablolar satır düzeyinde güvenlik (FORCE RLS) altında olduğu için yedek, uygulama kullanıcısıyla değil PostgreSQL
  yöneticisiyle (postgres) alınır. Uygulamaya RLS'yi aşan yetki verilmez. Parola bu betiğe verilmez; pgpass dosyasından
  okunur (Windows: %APPDATA%\postgresql\pgpass.conf, satır: localhost:5432:*:postgres:<parola>). Parola repoya yazılmaz.
.EXAMPLE
  pwsh -File ops\yedek\yedekle.ps1 -Klasor "D:\BitsOtoTrade\yedek"
#>
param(
    [string]$Klasor = $(if ($IsWindows -or $env:OS -eq 'Windows_NT') { 'C:\BitsOtoTrade\yedek' } else { "$HOME/bitsoto-yedek" }),
    [string]$Veritabani = 'bitsoto',
    [string]$Sunucu = 'localhost',
    [int]$Port = 5432,
    [string]$Kullanici = 'postgres',
    [int]$Saklanan = 14,
    [string]$PgBin = ''
)
$ErrorActionPreference = 'Stop'
function Arac([string]$ad) { if ($PgBin) { Join-Path $PgBin $ad } else { $ad } }
New-Item -ItemType Directory -Force -Path $Klasor | Out-Null
$gunluk = Join-Path $Klasor 'yedek.log'
function Yaz([string]$m) { $s = "$(Get-Date -Format 'yyyy-MM-ddTHH:mm:ssK') $m"; Add-Content -Path $gunluk -Value $s; Write-Output $s }

$dosya = Join-Path $Klasor ("{0}-{1}.dump" -f $Veritabani, (Get-Date -Format 'yyyyMMdd-HHmmss'))
& (Arac 'pg_dump') -h $Sunucu -p $Port -U $Kullanici -d $Veritabani -Fc --no-password -f $dosya
if ($LASTEXITCODE -ne 0) { Yaz "HATA pg_dump çıkış kodu $LASTEXITCODE"; exit 1 }

# Doğrulama: arşivin içindekiler okunabiliyor ve ana tablolar var mı.
$liste = & (Arac 'pg_restore') --list $dosya
if ($LASTEXITCODE -ne 0) { Yaz "HATA yedek okunamadı: $dosya"; exit 1 }
foreach ($tablo in 'hesaplar', 'uyarilar', 'islem_durumlari') {
    if (-not ($liste | Select-String -SimpleMatch "TABLE DATA public $tablo ")) { Yaz "HATA yedekte $tablo verisi yok: $dosya"; exit 1 }
}
$boyut = [math]::Round((Get-Item $dosya).Length / 1MB, 2)
Yaz "Yedek alındı: $dosya ($boyut MB)"

# Saklama: en yeni $Saklanan yedek kalır; yalnız bu betiğin adlandırdığı dosyalar silinir.
$eskiler = Get-ChildItem -Path $Klasor -Filter "$Veritabani-*.dump" | Sort-Object Name -Descending | Select-Object -Skip $Saklanan
foreach ($e in $eskiler) { Remove-Item -LiteralPath $e.FullName; Yaz "Eski yedek silindi: $($e.Name)" }
exit 0
