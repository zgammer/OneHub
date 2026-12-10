# Builds OneHub and packs it into installer\output\OneHub-Setup-<version>.exe
# Needs Inno Setup 6: winget install JRSoftware.InnoSetup
$ErrorActionPreference = 'Stop'

$iscc = Get-ChildItem "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found. Install it: winget install JRSoftware.InnoSetup' }

& "$PSScriptRoot\publish.ps1"

& $iscc.FullName "$PSScriptRoot\installer\OneHub.iss"
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed' }

Get-ChildItem "$PSScriptRoot\installer\output\*.exe" | ForEach-Object { Write-Host "Done: $($_.FullName)" }
