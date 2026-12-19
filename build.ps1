# Builds Shortcut-Assist.exe for 64-bit Windows (.NET Framework 4.8, no install needed to run it).
# Requires the .NET SDK (https://dotnet.microsoft.com/download) on the machine that builds.
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/ShortcutAssist.csproj'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
$built = Join-Path $PSScriptRoot 'src/bin/Release/net48/Shortcut Assist.exe'
Copy-Item -LiteralPath $built -Destination (Join-Path $PSScriptRoot 'Shortcut-Assist.exe') -Force
Write-Output 'Built Shortcut-Assist.exe'
