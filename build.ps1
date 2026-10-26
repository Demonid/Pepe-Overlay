# Script de compilación para Money Overlay
Write-Host "Compilando MoneyOverlay.exe..." -ForegroundColor Cyan

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    Write-Error "No se encontró el compilador de C# en: $csc"
    exit 1
}

$libDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$args = @(
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/lib:$libDir",
    "/r:PresentationCore.dll",
    "/r:PresentationFramework.dll",
    "/r:WindowsBase.dll",
    "/r:System.Xaml.dll",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll",
    "/out:MoneyOverlay.exe",
    "MoneyOverlay.cs"
)

& $csc $args

if ($LASTEXITCODE -eq 0) {
    Write-Host "¡Compilación exitosa! Archivo generado: MoneyOverlay.exe" -ForegroundColor Green
} else {
    Write-Host "Error en la compilación." -ForegroundColor Red
}
