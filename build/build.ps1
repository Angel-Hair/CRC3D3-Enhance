param(
    [string]$GameDir = 'D:\crc3d3',
    [string]$Configuration = 'Release',
    [switch]$Deploy,
    [switch]$Pack,
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$name = 'Crc3d3.Enhance'
$project = Join-Path $root "src\$name\$name.csproj"
$dll = Join-Path $root "src\$name\bin\$Configuration\$name.dll"
$dist = Join-Path $root "dist\BepInEx\plugins\$name"

function Get-Python {
    $python = Get-Command python -ErrorAction SilentlyContinue
    if (-not $python) {
        throw 'python not found. Install Python 3.10+ (needed for packaging and the i18n check).'
    }
    return $python.Source
}

$python = Get-Python

if (-not $NoBuild) {
    if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'CRC 3D 3_Data\Managed\Assembly-CSharp.dll'))) {
        throw "Assembly-CSharp.dll not found under $GameDir"
    }

    & dotnet build $project -c $Configuration "-p:GameDir=$GameDir"
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed: $LASTEXITCODE" }
    if (-not (Test-Path -LiteralPath $dll)) { throw "Build output not found: $dll" }
}

& $python (Join-Path $root 'tools\i18n_check.py')
if ($LASTEXITCODE -ne 0) { throw "i18n check failed: $LASTEXITCODE" }

# dist 入库：CI 没有游戏程序集，编不出 DLL，只能拿这份产物打包。
New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item -LiteralPath $dll -Destination (Join-Path $dist "$name.dll") -Force
foreach ($doc in 'README.md', 'README.en.md', 'LICENSE') {
    $source = Join-Path $root $doc
    if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination (Join-Path $dist $doc) -Force }
}

& $python (Join-Path $root 'build\package.py') --write-build-info
if ($LASTEXITCODE -ne 0) { throw "write build-info failed: $LASTEXITCODE" }

Write-Host "Built: $dll"
Write-Host "Dist:  $dist"

if ($Pack) {
    & $python (Join-Path $root 'build\package.py') --out $root
    if ($LASTEXITCODE -ne 0) { throw "pack failed: $LASTEXITCODE" }
}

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
    Copy-Item -LiteralPath (Join-Path $dist "$name.dll") -Destination (Join-Path $target "$name.dll") -Force
    Copy-Item -LiteralPath (Join-Path $dist 'build-info.json') -Destination (Join-Path $target 'build-info.json') -Force
    foreach ($doc in 'README.md', 'README.en.md', 'LICENSE') {
        $source = Join-Path $dist $doc
        if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination (Join-Path $target $doc) -Force }
    }
    Write-Host "Deployed: $target"
}
