# Собирает один OneHub.exe, которому не нужен установленный .NET.
$ErrorActionPreference = 'Stop'

dotnet test "$PSScriptRoot\GameLauncher.slnx"
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }

dotnet publish "$PSScriptRoot\GameLauncher\GameLauncher.csproj" -c Release -r win-x64 --self-contained `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false `
    -o "$PSScriptRoot\dist"
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }

Write-Host "Done: $PSScriptRoot\dist\OneHub.exe"
