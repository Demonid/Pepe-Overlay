# Script para crear accesos directos de Money Overlay
param(
    [switch]$Startup
)

$wshShell = New-Object -ComObject WScript.Shell
$exePath = Join-Path $PSScriptRoot "MoneyOverlay.exe"

if (-not (Test-Path $exePath)) {
    Write-Error "MoneyOverlay.exe no existe. Ejecuta primero build.ps1."
    exit 1
}

if ($Startup) {
    $startupFolder = [Environment]::GetFolderPath("Startup")
    $shortcutPath = Join-Path $startupFolder "MoneyOverlay.lnk"
    $shortcut = $wshShell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exePath
    $shortcut.WorkingDirectory = $PSScriptRoot
    $shortcut.Description = "Money Overlay HUD"
    $shortcut.Save()
    Write-Host "Acceso directo agregado a Inicio de Windows: $shortcutPath" -ForegroundColor Green
} else {
    $desktopFolder = [Environment]::GetFolderPath("Desktop")
    $shortcutPath = Join-Path $desktopFolder "Money Overlay.lnk"
    $shortcut = $wshShell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exePath
    $shortcut.WorkingDirectory = $PSScriptRoot
    $shortcut.Description = "Money Overlay HUD"
    $shortcut.Save()
    Write-Host "Acceso directo creado en el Escritorio: $shortcutPath" -ForegroundColor Green
}
