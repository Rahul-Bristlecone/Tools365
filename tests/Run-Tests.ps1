param([switch]$UnitOnly)

$ErrorActionPreference = 'Stop'
function Invoke-Tools365Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $args failed with exit code $LASTEXITCODE" }
}

$previousExe = $env:TOOLS365_EXE
Push-Location $PSScriptRoot
try {
    Invoke-Tools365Dotnet restore Tools365.Tests --locked-mode
    Invoke-Tools365Dotnet test --project Tools365.Tests --no-restore
    if ($UnitOnly) { return }

    Invoke-Tools365Dotnet restore Tools365.FlaUI.Tests --locked-mode
    $storage = [System.IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'Tools365.FlaUI.Tests/obj/tracker-data'))
    Invoke-Tools365Dotnet build ../Tools365.csproj -c Release '-p:Platform=x64' `
        "-p:TrackerDirectory=$($storage.FullName)" `
        '-p:WindowsPackageType=None' '-p:WindowsAppSDKSelfContained=true' `
        '-p:IntermediateOutputPath=obj/flaui/' '-p:OutputPath=bin/flaui/'
    $env:TOOLS365_EXE = (Resolve-Path ../bin/flaui/Tools365.exe).Path
    Invoke-Tools365Dotnet test --project Tools365.FlaUI.Tests --no-restore
}
finally {
    $env:TOOLS365_EXE = $previousExe
    Pop-Location
}
