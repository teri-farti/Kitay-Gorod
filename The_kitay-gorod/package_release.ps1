param([string]$BuildRoot = $PSScriptRoot)

$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$build = Join-Path $BuildRoot 'Windows-2.1.0'
$release = Join-Path $project 'Build\Release'
$archive = Join-Path $release 'KitayGorod-2.1.0.7z'
$output = Join-Path $release 'KitayGorod-2.1.0.exe'

$sevenZip = (Get-Command 7z.exe -ErrorAction SilentlyContinue).Source
if (-not $sevenZip) { $sevenZip = 'C:\Program Files\7-Zip\7z.exe' }
if (-not (Test-Path $build)) { throw "Unity build not found: $build" }
if (-not (Test-Path $sevenZip)) { throw 'Install 7-Zip, then rerun this script.' }
$sfxModule = Join-Path (Split-Path -Parent $sevenZip) '7z.sfx'
if (-not (Test-Path $sfxModule -PathType Leaf)) { throw "7-Zip SFX module not found: $sfxModule" }

New-Item -ItemType Directory -Path $release -Force | Out-Null
Remove-Item -LiteralPath $archive, $output -Force -ErrorAction SilentlyContinue

Push-Location $BuildRoot
try {
    & $sevenZip a -t7z -mx=3 $archive 'Windows-2.1.0' '-xr!The kitay-gorod_BurstDebugInformation_DoNotShip'
    if ($LASTEXITCODE -ne 0) { throw "7-Zip archive creation failed: $LASTEXITCODE" }
} finally { Pop-Location }

$stream = [IO.File]::Create($output)
try {
    foreach ($file in @($sfxModule, $archive)) {
        $input = [IO.File]::OpenRead($file)
        try { $input.CopyTo($stream) } finally { $input.Dispose() }
    }
} finally { $stream.Dispose() }

& $sevenZip t $output
if ($LASTEXITCODE -ne 0) { throw "Release package verification failed: $LASTEXITCODE" }
Get-Item -LiteralPath $output | Select-Object FullName, Length
