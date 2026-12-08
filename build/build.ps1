param(
    [string]$GameDir = 'D:\crc3d3',
    [string]$Configuration = 'Release',
    [switch]$Deploy
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$name = 'Crc3d3.Enhance'
$project = Join-Path $root "src\$name\$name.csproj"
$dll = Join-Path $root "src\$name\bin\$Configuration\$name.dll"
$dist = Join-Path $root "dist\BepInEx\plugins\$name"

if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'CRC 3D 3_Data\Managed\Assembly-CSharp.dll'))) {
    throw "Assembly-CSharp.dll not found under $GameDir"
}

& dotnet build $project -c $Configuration "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed: $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $dll)) { throw "Build output not found: $dll" }

New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item -LiteralPath $dll -Destination (Join-Path $dist "$name.dll") -Force
$readme = Join-Path $root 'README.md'
if (Test-Path -LiteralPath $readme) { Copy-Item -LiteralPath $readme -Destination (Join-Path $dist 'README.md') -Force }
Write-Host "Built: $dll"
Write-Host "Dist:  $dist"

if ($Deploy) {
    $running = Get-Process -Name 'CRC 3D 3' -ErrorAction SilentlyContinue
    if ($running) { throw "CRC 3D 3 is running. Close the game before -Deploy." }

    # 0.3.0 之前的插件目录叫 Crc3d3.ModMenu；留着会让两个插件同时加载、重复打补丁。
    $legacy = Join-Path $GameDir 'BepInEx\plugins\Crc3d3.ModMenu'
    if (Test-Path -LiteralPath $legacy) {
        $resolved = (Resolve-Path -LiteralPath $legacy).Path
        if ($resolved -eq $legacy) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
            Write-Host "Removed legacy plugin: $legacy"
        } else {
            Write-Warning "Skip legacy removal, unexpected path: $resolved"
        }
    }

    $target = Join-Path $GameDir "BepInEx\plugins\$name"
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item -LiteralPath $dll -Destination (Join-Path $target "$name.dll") -Force
    if (Test-Path -LiteralPath $readme) { Copy-Item -LiteralPath $readme -Destination (Join-Path $target 'README.md') -Force }
    Write-Host "Deployed: $target"
}
