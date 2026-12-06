param(
    [string]$GameDir = 'D:\crc3d3',
    [string]$Configuration = 'Release',
    [switch]$Deploy
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\Crc3d3.ModMenu\Crc3d3.ModMenu.csproj'
$dll = Join-Path $root "src\Crc3d3.ModMenu\bin\$Configuration\Crc3d3.ModMenu.dll"
$dist = Join-Path $root 'dist\BepInEx\plugins\Crc3d3.ModMenu'

if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'CRC 3D 3_Data\Managed\Assembly-CSharp.dll'))) {
    throw "Assembly-CSharp.dll not found under $GameDir"
}

& dotnet build $project -c $Configuration "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed: $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $dll)) { throw "Build output not found: $dll" }

New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item -LiteralPath $dll -Destination (Join-Path $dist 'Crc3d3.ModMenu.dll') -Force
$readme = Join-Path $root 'README.md'
if (Test-Path -LiteralPath $readme) { Copy-Item -LiteralPath $readme -Destination (Join-Path $dist 'README.md') -Force }
Write-Host "Built: $dll"
Write-Host "Dist:  $dist"

if ($Deploy) {
    $running = Get-Process -Name 'CRC 3D 3' -ErrorAction SilentlyContinue
    if ($running) { throw "CRC 3D 3 is running. Close the game before -Deploy." }
    $target = Join-Path $GameDir 'BepInEx\plugins\Crc3d3.ModMenu'
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item -LiteralPath $dll -Destination (Join-Path $target 'Crc3d3.ModMenu.dll') -Force
    if (Test-Path -LiteralPath $readme) { Copy-Item -LiteralPath $readme -Destination (Join-Path $target 'README.md') -Force }
    Write-Host "Deployed: $target"
}
