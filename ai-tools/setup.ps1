<#
  BitsOtoTrade ai-tools yerel kurulumu. Tekrar çalıştırmak zararsızdır.
  - .claude\skills ve .agents\skills -> ai-tools\skills keşif bağlantılarını kurar
    (Windows: dizin bağlantısı/junction, yönetici yetkisi gerekmez; diğer sistemler: sembolik bağlantı)
  - BITSOTO_AI_TOOLS_DIR kullanıcı ortam değişkenini tanımlar
  - git commit öncesi kontrolünü (ai-tools\git-hooks\pre-commit) etkinleştirir
  Gerçek sır üretmez, ağ erişimi yapmaz.

  Kullanım (repo kökünde):  powershell -ExecutionPolicy Bypass -File ai-tools\setup.ps1
#>
$ErrorActionPreference = 'Stop'

$aiTools = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo    = Split-Path -Parent $aiTools
$skills  = Join-Path $aiTools 'skills'
$sorun   = 0

function Bagla([string]$goreli) {
    $yol = Join-Path $repo $goreli
    $ust = Split-Path -Parent $yol
    if (-not (Test-Path $ust)) { New-Item -ItemType Directory -Path $ust | Out-Null }

    $item = Get-Item -LiteralPath $yol -Force -ErrorAction SilentlyContinue
    if ($item) {
        if ($item.LinkType) {
            $hedef = @($item.Target)[0]
            if ((Resolve-Path -LiteralPath $hedef -ErrorAction SilentlyContinue).Path -eq (Resolve-Path -LiteralPath $skills).Path) {
                Write-Host "[var]     $goreli -> ai-tools\skills"
                return
            }
            Write-Host "[düzelt]  $goreli başka bir yeri gösteriyordu ($hedef); yeniden bağlanıyor"
            $item.Delete()
        }
        elseif (@(Get-ChildItem -LiteralPath $yol -Force).Count -eq 0) {
            Remove-Item -LiteralPath $yol -Force
        }
        else {
            Write-Host "[DUR]     $goreli gerçek ve dolu bir klasör. İçeriğini kontrol edip taşıyın, sonra tekrar çalıştırın." -ForegroundColor Red
            $script:sorun++
            return
        }
    }

    $tur = if ($IsWindows -or $env:OS -eq 'Windows_NT') { 'Junction' } else { 'SymbolicLink' }
    New-Item -ItemType $tur -Path $yol -Target $skills | Out-Null
    Write-Host "[kuruldu] $goreli -> ai-tools\skills ($tur)"
}

Bagla '.claude\skills'.Replace('\', [IO.Path]::DirectorySeparatorChar)
Bagla '.agents\skills'.Replace('\', [IO.Path]::DirectorySeparatorChar)

if ($env:BITSOTO_AI_TOOLS_DIR -ne $aiTools) {
    [Environment]::SetEnvironmentVariable('BITSOTO_AI_TOOLS_DIR', $aiTools, 'User')
    $env:BITSOTO_AI_TOOLS_DIR = $aiTools
    Write-Host "[kuruldu] BITSOTO_AI_TOOLS_DIR = $aiTools (yeni açılan pencerelerde geçerli)"
} else {
    Write-Host "[var]     BITSOTO_AI_TOOLS_DIR = $aiTools"
}

if (Get-Command git -ErrorAction SilentlyContinue) {
    $mevcut = (& git -C $repo config --get core.hooksPath) 2>$null
    if ($mevcut -eq 'ai-tools/git-hooks') {
        Write-Host "[var]     git core.hooksPath = ai-tools/git-hooks"
    } elseif ($LASTEXITCODE -ne 0 -and -not (Test-Path (Join-Path $repo '.git'))) {
        Write-Host "[atlandı] $repo bir git deposu değil; pre-commit etkinleştirilmedi" -ForegroundColor Yellow
    } else {
        & git -C $repo config core.hooksPath ai-tools/git-hooks
        Write-Host "[kuruldu] git core.hooksPath = ai-tools/git-hooks (pre-commit etkin)"
    }
} else {
    Write-Host "[atlandı] git bulunamadı; pre-commit etkinleştirilmedi" -ForegroundColor Yellow
    $sorun++
}

$skillSayisi = @(Get-ChildItem -LiteralPath (Join-Path (Join-Path $repo '.claude') 'skills') -Directory -ErrorAction SilentlyContinue).Count
Write-Host "Keşif bağlantısından görünen skill sayısı: $skillSayisi"
if ($sorun -gt 0) { exit 1 }
