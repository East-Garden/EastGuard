#requires -Version 7.0
param(
    [ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')]
    [string]$Version,
    [ValidateSet('All', 'Tool', 'Windows')]
    [string]$Distribution = 'All'
)

$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    if (!$Version) { $Version = (& "$PSScriptRoot/Get-PackageVersion.ps1").Version }

    if ($Distribution -in 'All', 'Tool') {
        dotnet pack src/EastGuard.Cli -c Release -p:Version=$Version -o artifacts/packages
        if ($LASTEXITCODE) { throw 'CLI packaging failed.' }
        $package = "artifacts/packages/EastGuard.Cli.$Version.nupkg"
        if (!(Test-Path -LiteralPath $package -PathType Leaf)) { throw "Missing $package" }
    }

    if ($Distribution -in 'All', 'Windows') {
        # Extract the bundled Roslyn assemblies and their adjacent MSBuild hosts together.
        $publish = "artifacts/publish/win-x64/$Version"
        dotnet publish src/EastGuard.Cli -c Release -r win-x64 --no-self-contained `
            -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true `
            -p:PackAsTool=false -p:DebugType=embedded -p:Version=$Version -o $publish
        if ($LASTEXITCODE) { throw 'Windows CLI publishing failed.' }

        $null = New-Item -ItemType Directory -Force -Path artifacts/windows
        $executable = "artifacts/windows/EastGuard.Cli.$Version.win-x64.exe"
        Copy-Item -LiteralPath "$publish/EastGuard.Cli.exe" -Destination $executable
        Write-Output "Packaged $executable"
    }
}
finally {
    Pop-Location
}
