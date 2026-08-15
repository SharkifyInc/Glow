$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $root "dist"

Write-Host "Publishing Glow.exe (single-file, self-contained)..." -ForegroundColor Cyan
dotnet publish (Join-Path $root "src\Glow\Glow.csproj") `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=None `
  -p:DebugSymbols=false `
  -o $out

Write-Host ""
if (Test-Path (Join-Path $out "Glow.exe")) {
    $size = (Get-Item (Join-Path $out "Glow.exe")).Length / 1MB
    Write-Host "Done: $out\Glow.exe ($([Math]::Round($size,1)) MB)" -ForegroundColor Green
} else {
    Write-Host "Publish failed: Glow.exe not found" -ForegroundColor Red
    exit 1
}