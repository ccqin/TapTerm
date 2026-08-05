# Build unsigned TapTerm.msix (self-contained, x64).
# Usage: powershell -ExecutionPolicy Bypass -File msix/build-msix.ps1
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = (Resolve-Path (Join-Path $here "..")).Path
$staging = Join-Path $here "_staging"
$msixOut = Join-Path $here "TapTerm.msix"
$sdk = "C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64"

Write-Host "==> publish (self-contained, x64)"
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
dotnet publish "$root/src/TapTerm.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $staging
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

Write-Host "==> stage manifest + assets"
# MakeAppx requires the manifest filename to be exactly AppxManifest.xml
Copy-Item "$here/Package.appxmanifest" (Join-Path $staging "AppxManifest.xml") -Force
Copy-Item "$here/assets" (Join-Path $staging "assets") -Recurse -Force

Write-Host "==> makepri (resources.pri)"
& "$sdk/makepri.exe" createconfig /cf (Join-Path $staging "priconfig.xml") /dq en-US 2>$null | Out-Null
& "$sdk/makepri.exe" new /pr $staging /cf (Join-Path $staging "priconfig.xml") /of (Join-Path $staging "resources.pri")
Remove-Item (Join-Path $staging "priconfig.xml") -ErrorAction SilentlyContinue

Write-Host "==> makeappx pack"
& "$sdk/makeappx.exe" pack /d $staging /p $msixOut /o
if ($LASTEXITCODE -ne 0) { throw "makeappx failed" }

Write-Host ""
Write-Host "DONE: $msixOut"
Write-Host "  Local install needs self-signing (see STORE.md). Upload to Store directly."
