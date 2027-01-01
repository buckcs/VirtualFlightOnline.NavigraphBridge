$ErrorActionPreference = "Stop"

$project = Join-Path $PSScriptRoot "VirtualFlightOnline.NavigraphBridge.vbproj"
$output = Join-Path $PSScriptRoot "publish\win-x64"
$exe = Join-Path $output "VirtualFlightOnline.NavigraphBridge.exe"

if (-not (Test-Path $project)) {
    throw "Project file not found: $project"
}

Write-Host "Publishing VirtualFlight.Online Navigraph Bridge (VB.NET, .NET 10)..."
Write-Host "Project: $project"
Write-Host "Output:  $output"
Write-Host ""

if (Test-Path $output) {
    Remove-Item $output -Recurse -Force
}
New-Item -ItemType Directory -Path $output -Force | Out-Null

dotnet publish $project `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $output `
    -p:UseAppHost=true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    --verbosity normal

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE. Review the build output above."
}

if (-not (Test-Path $exe)) {
    $files = if (Test-Path $output) {
        (Get-ChildItem $output -File | Select-Object -ExpandProperty Name) -join ", "
    } else {
        "(output directory was not created)"
    }
    throw "Publish reported success, but the expected EXE was not found: $exe. Files present: $files"
}

$config = Join-Path $output "appsettings.json"
if (-not (Test-Path $config)) {
    throw "The EXE was published, but appsettings.json is missing from $output"
}

Write-Host ""
Write-Host "Publish successful." -ForegroundColor Green
Write-Host "Executable: $exe"
Write-Host "Configuration: $config"
Write-Host ""
Write-Host "Distribute the EXE and appsettings.json together."
Write-Host "Navigraph Simlink must be installed and running on the target PC."
