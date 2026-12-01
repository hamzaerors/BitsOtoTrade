<#
.SYNOPSIS
  Windows Görev Zamanlayıcı'ya yedek görevlerini kaydeder (yönetici PowerShell'de bir kez):
    - her gece 03:15 mantıksal yedek (yedekle.ps1, pg_dump, son 14 yedek)
    - -TemelKlasor ve -Arsiv verilirse her pazar 04:00 temel yedek (temel-yedek-al.ps1; WAL arşiviyle zamana dönüş, KURTARMA.md)
  Görevler pgpass dosyası olan Windows kullanıcısıyla çalışır; parola sorulmaz ve saklanmaz.
#>
param(
    [string]$Klasor = 'C:\BitsOtoTrade\yedek', [string]$PgBin = 'C:\Program Files\PostgreSQL\17\bin', [string]$Saat = '03:15',
    [string]$TemelKlasor = '', [string]$Arsiv = ''
)
$ayar = New-ScheduledTaskSettingsSet -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Hours 2)

$betik = Join-Path $PSScriptRoot 'yedekle.ps1'
$eylem = New-ScheduledTaskAction -Execute 'pwsh.exe' -Argument "-NoProfile -File `"$betik`" -Klasor `"$Klasor`" -PgBin `"$PgBin`""
Register-ScheduledTask -TaskName 'BitsOtoTrade Gece Yedegi' -Action $eylem -Trigger (New-ScheduledTaskTrigger -Daily -At $Saat) -Settings $ayar `
    -Description 'pg_dump, son 14 yedek' -Force

if ($TemelKlasor -and $Arsiv) {
    $temel = Join-Path $PSScriptRoot 'temel-yedek-al.ps1'
    $eylem2 = New-ScheduledTaskAction -Execute 'pwsh.exe' -Argument "-NoProfile -File `"$temel`" -Klasor `"$TemelKlasor`" -Arsiv `"$Arsiv`" -PgBin `"$PgBin`""
    Register-ScheduledTask -TaskName 'BitsOtoTrade Temel Yedek' -Action $eylem2 -Trigger (New-ScheduledTaskTrigger -Weekly -DaysOfWeek Sunday -At '04:00') `
        -Settings $ayar -Description 'pg_basebackup + doğrulama, son 2 temel yedek, eski WAL temizliği' -Force
}
