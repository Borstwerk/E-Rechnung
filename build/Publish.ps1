<#
.SYNOPSIS
    Veröffentlicht die Anwendung als eigenständiges Paket für win-x64.

.DESCRIPTION
    Das Ergebnis enthält die .NET-Laufzeit und läuft ohne vorherige
    Installation eines Frameworks. Es ist die Grundlage für den Installer
    und für die tragbare ZIP-Fassung.
#>
[CmdletBinding()]
param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..' 'artifacts' 'publish' 'win-x64')
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..' 'src' 'EInvoiceSender.App' 'EInvoiceSender.App.csproj'

if (Test-Path $OutputDirectory) {
    Remove-Item $OutputDirectory -Recurse -Force
}

Write-Host "Anwendung wird veröffentlicht nach $OutputDirectory ..." -ForegroundColor Cyan
dotnet publish $project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishReadyToRun=true `
    -o $OutputDirectory
if ($LASTEXITCODE -ne 0) { throw "Das Veröffentlichen ist fehlgeschlagen." }

$exe = Join-Path $OutputDirectory 'EInvoiceSender.exe'
if (-not (Test-Path $exe)) { throw "EInvoiceSender.exe fehlt im Veröffentlichungsordner." }

# Pakete bringen mitunter eigene Fehlersuchdateien mit; die von SkiaSharp ist
# rund 100 MB groß. Das Projekt der Anwendung nimmt sie heraus
# (ER-072-PKG-01). Hier fällt auf, wenn doch wieder eine durchkommt.
$foreignSymbols = @(Get-ChildItem -LiteralPath $OutputDirectory -Recurse -File -Filter '*.pdb' |
    Where-Object Name -NotIn 'EInvoiceSender.pdb', 'EInvoiceSender.Core.pdb')
if ($foreignSymbols.Count -ne 0) {
    throw "Fehlersuchdateien fremder Pakete im Veröffentlichungsordner: $($foreignSymbols.Name -join ', ')"
}

Write-Host "Veröffentlichung erfolgreich: $exe" -ForegroundColor Green
