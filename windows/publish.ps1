param(
    [ValidateSet("x64")][string]$Architecture = "x64",
    [string]$Configuration = "Release",
    [string]$InnoCompiler = $env:INNO_SETUP_COMPILER,
    [switch]$SkipNative
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$native = Join-Path $root "build/native"
$stage = Join-Path $root "build/payload"
$outputDir = Join-Path $root "dist"
$models = @(
    "sprime7_350000_f16.gguf",
    "scnet7_500000.gguf",
    "erhu_v350000_f16.gguf"
)

function Invoke-Checked([string]$program, [string[]]$arguments) {
    & $program @arguments
    if ($LASTEXITCODE -ne 0) { throw "$program failed with exit code $LASTEXITCODE." }
}

if ($Architecture -ne "x64") { throw "Only Windows x64 is supported." }

$modelsDir = Join-Path $root "models"
foreach ($name in $models) {
    $path = Join-Path $modelsDir $name
    if (!(Test-Path -LiteralPath $path) -or (Get-Item -LiteralPath $path).Length -lt 1048576) {
        throw "Missing model: $path. Model weights are licensed separately and are not in the repository; see models/README.md."
    }
}
if (!(Test-Path -LiteralPath (Join-Path $modelsDir "models.json"))) {
    throw "Missing models/models.json."
}

if (!$SkipNative) {
    if (!$env:VULKAN_SDK -or !(Test-Path (Join-Path $env:VULKAN_SDK "Bin/glslc.exe"))) {
        throw "Install the Vulkan SDK (https://vulkan.lunarg.com/sdk/home) and open a new terminal so VULKAN_SDK is set."
    }
    $nativeBuild = @("-S", (Join-Path $PSScriptRoot "native"), "-B", $native,
        "-A", "x64", "-DGGML_NATIVE=OFF", "-DSRF_USE_METAL=OFF")
    Invoke-Checked "cmake" $nativeBuild
    Invoke-Checked "cmake" @("--build", $native, "--config", $Configuration, "--target", "separatit_native", "--parallel")
}
$dll = Join-Path $native "$Configuration/separatit_native.dll"
if (!(Test-Path -LiteralPath $dll)) {
    throw "Native library not found: $dll. Run without -SkipNative first."
}

if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
Invoke-Checked "dotnet" @("publish", (Join-Path $PSScriptRoot "Separatit/Separatit.csproj"), "-c", $Configuration,
    "-r", "win-$Architecture", "--self-contained", "true", "-o", $stage, "-p:SeparatitNativeDll=$dll")

$stageModels = Join-Path $stage "models"
New-Item -ItemType Directory -Path $stageModels -Force | Out-Null
foreach ($name in $models) { Copy-Item -LiteralPath (Join-Path $modelsDir $name) -Destination $stageModels }
Copy-Item -LiteralPath (Join-Path $modelsDir "models.json") -Destination $stageModels

$driver = Get-Content (Join-Path $PSScriptRoot "Separatit/Assets/VBCable.json") -Raw | ConvertFrom-Json
$cableArchive = Join-Path $root "build/VB-CABLE.zip"
if (!(Test-Path -LiteralPath $cableArchive) -or (Get-FileHash -LiteralPath $cableArchive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $driver.sha256.ToLowerInvariant()) {
    Invoke-WebRequest -Uri $driver.url -OutFile $cableArchive
}
if ((Get-FileHash -LiteralPath $cableArchive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $driver.sha256.ToLowerInvariant()) {
    throw "The official VB-CABLE archive failed SHA-256 verification."
}
$cableDir = Join-Path $root "build/vbcable"
if (Test-Path -LiteralPath $cableDir) { Remove-Item -LiteralPath $cableDir -Recurse -Force }
Expand-Archive -LiteralPath $cableArchive -DestinationPath $cableDir -Force
$drivers = Join-Path $stage "drivers"
New-Item -ItemType Directory -Path $drivers -Force | Out-Null
Copy-Item -LiteralPath $cableArchive -Destination $drivers
Copy-Item -LiteralPath (Join-Path $PSScriptRoot "VBCable-NOTICE.txt") -Destination $drivers
$eigenLicense = Join-Path $native "SCNet-Eigen-LICENSE.txt"
if (Test-Path -LiteralPath $eigenLicense) { Copy-Item -LiteralPath $eigenLicense -Destination (Join-Path $stage "licenses") }

if (!$InnoCompiler) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { $InnoCompiler = $cmd.Source }
    else { $InnoCompiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" }
}
if (!(Test-Path -LiteralPath $InnoCompiler)) {
    throw "Install Inno Setup 6 or set INNO_SETUP_COMPILER to the path to ISCC.exe."
}

$project = [xml](Get-Content (Join-Path $PSScriptRoot "Separatit/Separatit.csproj") -Raw)
$version = [string]$project.Project.PropertyGroup.Version
$fileVersion = [string]$project.Project.PropertyGroup.FileVersion
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
Invoke-Checked $InnoCompiler @("/DAppVersion=$version", "/DAppFileVersion=$fileVersion", "/DStageDir=$stage",
    "/DVbCableDir=$cableDir", "/DOutputDir=$outputDir", (Join-Path $PSScriptRoot "KoreLive.iss"))
