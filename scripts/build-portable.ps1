$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
$Proj = Join-Path $Root "src\Q99\Q99.csproj"
$OutDir = Join-Path $Root "dist\Q99-Portable-win-x64"
$CoresSrc = Join-Path $Root "src\Q99\bin-cores"

if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Path $OutDir | Out-Null

dotnet publish $Proj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:DebugType=None `
  -p:DebugSymbols=false `
  -o $OutDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

New-Item -ItemType File -Path (Join-Path $OutDir "portable.flag") -Force | Out-Null

$CoresDest = Join-Path $OutDir "bin-cores"
New-Item -ItemType Directory -Path $CoresDest | Out-Null
if (Test-Path $CoresSrc) {
    Copy-Item "$CoresSrc\*" $CoresDest -Recurse -Force
}

$ZipPath = Join-Path $Root "dist\Q99-Portable-win-x64.zip"
if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
Compress-Archive -Path "$OutDir\*" -DestinationPath $ZipPath -CompressionLevel Optimal

Write-Host "Portable ready: $ZipPath" -ForegroundColor Green
