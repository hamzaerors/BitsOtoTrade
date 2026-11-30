<#
.SYNOPSIS
  Windows Görev Zamanlayıcı'ya her gece 03:15'te çalışan yedek görevini kaydeder (yönetici PowerShell'de bir kez).
  Görev, pgpass dosyası olan Windows kullanıcısıyla çalışır; parola sorulmaz ve saklanmaz.
#>
param([string]$Klasor = 'C:\BitsOtoTrade\yedek', [string]$PgBin = 'C:\Program Files\PostgreSQL\17\bin', [string]$Saat = '03:15')
$betik = Join-Path $PSScriptRoot 'yedekle.ps1'
$eylem = New-ScheduledTaskAction -Execute 'pwsh.exe' -Argument "-NoProfile -File `"$betik`" -Klasor `"$Klasor`" -PgBin `"$PgBin`""
$tetik = New-ScheduledTaskTrigger -Daily -At $Saat
$ayar = New-ScheduledTaskSettingsSet -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Hours 2)
Register-ScheduledTask -TaskName 'BitsOtoTrade Gece Yedegi' -Action $eylem -Trigger $tetik -Settings $ayar -Description 'pg_dump, son 14 yedek' -Force
