<#
.SYNOPSIS
  Zamana dönüş (PITR) kurtarma tatbikatı (PRJ-0004 T18): temel yedeği ve WAL arşivini GEÇİCİ bir klasöre, GEÇİCİ bir portta açılan
  ayrı bir PostgreSQL sunucusuna geri yükler, istenen ana kadar ilerletir, doğrular ve siler. Canlı sunucuya ve arşive yazmaz.
.DESCRIPTION
  Ölçülen süre kurtarma süresidir (RTO). Doğrulama: ana tablolardaki satır sayıları, RLS'in yerinde olduğu ve (verilirse) hedef
  andan sonra yazılmış uyarı olmadığı. Linux'ta PostgreSQL kök kullanıcıyla başlamadığı için betik postgres kullanıcısıyla çalıştırılır.
.EXAMPLE
  pwsh -File ops\yedek\kurtarma-tatbikati.ps1 -TemelYedek "D:\BitsOtoTrade\temel\temel-20261201-031500" -Arsiv "D:\BitsOtoTrade\wal" `
       -Hedef "2026-12-01 14:30:00+03" -PgBin "C:\Program Files\PostgreSQL\17\bin"
#>
param(
    [Parameter(Mandatory)] [string]$TemelYedek,
    [Parameter(Mandatory)] [string]$Arsiv,
    [string]$Hedef = '',              # boşsa arşivin sonuna kadar
    [int]$Port = 5499,
    [string]$PgBin = '',
    [string]$Veritabani = 'bitsoto'
)
$ErrorActionPreference = 'Stop'
function Arac([string]$ad) { if ($PgBin) { Join-Path $PgBin $ad } else { $ad } }
$windows = $IsWindows -or $env:OS -eq 'Windows_NT'
$sure = [Diagnostics.Stopwatch]::StartNew()
$gecici = Join-Path ([IO.Path]::GetTempPath()) ("bitsoto-tatbikat-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
$veri = Join-Path $gecici 'veri'
$arsiv = (Resolve-Path $Arsiv).Path
try {
    Copy-Item -Recurse -Path $TemelYedek -Destination $veri
    if (-not $windows) { & chmod 700 $veri }
    Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $veri 'postmaster.pid')
    $geriAl = if ($windows) { 'copy "{0}\%f" "%p"' -f $arsiv } else { "cp '{0}/%f' '%p'" -f $arsiv }
    $ayar = @(
        "port = $Port",
        "listen_addresses = 'localhost'",
        # Tatbikat sunucusu canlı arşive yazmamalı.
        "archive_mode = 'off'",
        "restore_command = '$($geriAl.Replace("'", "''"))'",
        "recovery_target_action = 'promote'"
    )
    if ($Hedef) { $ayar += "recovery_target_time = '$Hedef'" }
    if (-not $windows) { $ayar += "unix_socket_directories = '$gecici'" }
    Add-Content -Path (Join-Path $veri 'postgresql.auto.conf') -Value ($ayar -join [Environment]::NewLine)
    New-Item -ItemType File -Path (Join-Path $veri 'recovery.signal') | Out-Null

    & (Arac 'pg_ctl') -D $veri -l (Join-Path $gecici 'sunucu.log') -w -t 600 start | Out-Null
    if ($LASTEXITCODE) { Get-Content (Join-Path $gecici 'sunucu.log') -Tail 20; throw 'Tatbikat sunucusu başlamadı.' }
    $hostAd = if ($windows) { 'localhost' } else { $gecici }
    function Sql([string]$s) {
        $c = & (Arac 'psql') -h $hostAd -p $Port -U postgres -d $Veritabani --no-password -At -v ON_ERROR_STOP=1 -c $s
        if ($LASTEXITCODE) { throw "psql hatası: $s" }
        return $c
    }
    # Kurtarma bitene (sunucu yazılabilir olana) kadar bekle.
    for ($i = 0; $i -lt 600 -and (Sql 'SELECT pg_is_in_recovery()') -eq 't'; $i++) { Start-Sleep -Milliseconds 500 }
    if ((Sql 'SELECT pg_is_in_recovery()') -eq 't') { throw 'Kurtarma 5 dakikada bitmedi.' }
    $sure.Stop()

    $sayim = Sql ("SELECT string_agg(t || '=' || n, ' ' ORDER BY t) FROM (SELECT 'kullanicilar' t, count(*) n FROM kullanicilar UNION ALL " +
        "SELECT 'hesaplar', count(*) FROM hesaplar UNION ALL SELECT 'uyarilar', count(*) FROM uyarilar UNION ALL " +
        "SELECT 'islemler', count(*) FROM islemler UNION ALL SELECT 'mumlar', count(*) FROM mumlar) x")
    $rls = Sql "SELECT count(*) FROM pg_class WHERE relname IN ('hesaplar','islemler','islem_durumlari','oturumlar') AND relrowsecurity AND relforcerowsecurity"
    if ($rls -ne '4') { throw "Geri yüklenen veritabanında RLS eksik ($rls/4)." }
    Write-Output "Geri yüklenen: $sayim"
    if ($Hedef) {
        $sonra = Sql "SELECT count(*) FROM uyarilar WHERE olusturma > timestamptz '$Hedef'"
        if ($sonra -ne '0') { throw "Hedef andan sonra yazılmış $sonra uyarı var: kurtarma hedefi tutmadı." }
        Write-Output "Hedef an: $Hedef (sonrasında yazılan kayıt yok)"
    }
    Write-Output ("Kurtarma süresi (RTO ölçümü): {0:0.0} sn" -f $sure.Elapsed.TotalSeconds)
    Write-Output 'Kurtarma tatbikatı başarılı; RLS politikaları yerinde.'
}
finally {
    if (Test-Path (Join-Path $veri 'postmaster.pid')) { & (Arac 'pg_ctl') -D $veri -m fast -w stop | Out-Null }
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue $gecici
}
