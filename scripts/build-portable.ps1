param(
    [string]$Version = ""
)

$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
$Proj = Join-Path $Root "src\Q99\Q99.csproj"
$CoresSrc = Join-Path $Root "src\Q99\bin-cores"

if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$csproj = Get-Content $Proj
    $Version = $csproj.Project.PropertyGroup.Version | Select-Object -First 1
    if ([string]::IsNullOrWhiteSpace($Version)) { $Version = "1.0.0" }
}

# Generate Q99 icon via Windows PowerShell (System.Drawing built-in)
$IconScript = Join-Path $PSScriptRoot "generate-icon.ps1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File $IconScript
if ($LASTEXITCODE -ne 0) {
    throw "Icon generation failed with exit code $LASTEXITCODE"
}

function Publish-Package([string]$FolderName, [string]$ZipName, [bool]$SelfContained) {
    $OutDir = Join-Path $Root "dist\$FolderName"
    if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
    New-Item -ItemType Directory -Path $OutDir | Out-Null

    $scFlag = if ($SelfContained) { "true" } else { "false" }

    dotnet publish $Proj `
      -c Release `
      -r win-x64 `
      --self-contained $scFlag `
      -p:Version=$Version `
      -p:PublishSingleFile=true `
      -p:EnableCompressionInSingleFile=$scFlag `
      -p:IncludeNativeLibrariesForSelfExtract=$scFlag `
      -p:DebugType=None `
      -p:DebugSymbols=false `
      -o $OutDir

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish ($FolderName) failed with exit code $LASTEXITCODE"
    }

    New-Item -ItemType File -Path (Join-Path $OutDir "portable.flag") -Force | Out-Null

    $CoresDest = Join-Path $OutDir "bin-cores"
    New-Item -ItemType Directory -Path $CoresDest | Out-Null
    if (Test-Path $CoresSrc) {
        Copy-Item "$CoresSrc\*" $CoresDest -Recurse -Force
    }

    $ZipPath = Join-Path $Root "dist\$ZipName"
    if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
    Compress-Archive -Path "$OutDir\*" -DestinationPath $ZipPath -CompressionLevel Optimal
    Write-Host "Package ready: $ZipPath" -ForegroundColor Green
}

# 1) Full Portable (Self-contained) + staging folder for setup.iss
Publish-Package -FolderName "Q99-Portable-win-x64" -ZipName "Q99-Portable-v$Version-win-x64.zip" -SelfContained $true

# 2) Lite Portable (Framework-dependent, <1MB app binary)
Publish-Package -FolderName "Q99-Lite-win-x64" -ZipName "Q99-Lite-v$Version-win-x64.zip" -SelfContained $false
