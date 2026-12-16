#requires -Version 7.0
param([Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$scenario = Join-Path $root "artifacts/verification/$([Guid]::NewGuid().ToString('N'))"
$packages = Join-Path $root 'artifacts/packages'
$null = New-Item -ItemType Directory -Path "$scenario/Client","$scenario/Lib"

Push-Location $scenario
try {
    Set-Content Directory.Build.props @"
<Project>
  <ItemGroup>
    <PackageReference Include="EastGuard.Analyzers" Version="$Version" PrivateAssets="all" />
  </ItemGroup>
</Project>
"@
    Set-Content Demo.slnx @'
<Solution>
  <Project Path="Client/Client.csproj" />
  <Project Path="Lib/Lib.csproj" />
</Solution>
'@
    Set-Content Client/Client.csproj,Lib/Lib.csproj @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
</Project>
'@
    Set-Content .editorconfig @'
root = true
[*.cs]
csharp_prefer_braces = false
dotnet_diagnostic.EG0007.severity = none
'@
    Set-Content Client/Example.cs 'class Example { void Run(bool ok) { if (ok) return; } }'
    Set-Content Lib/Query.cs 'using System.Linq; class Query { object Run(int[] x) => x.Skip(1).ToList(); }'

    dotnet restore Demo.slnx --source $packages --packages ./cache -p:NuGetAudit=false -m:1
    if ($LASTEXITCODE) { throw 'Analyzer package restore failed.' }

    $output = dotnet build Demo.slnx --no-restore --nologo -m:1 -clp:NoSummary
    $output | Write-Output
    if ($LASTEXITCODE -or !($output -match 'Example.cs\(1,37\).*EG0004.*csharp_prefer_braces=false') -or
        !($output -match 'Query.cs\(1,\d+\).*EG0008') -or ($output -match 'EG0007|AD0001|CS8032|CS9057')) {
        throw 'Expected analyzer warnings from both projects with the configured severity and style.'
    }
}
finally {
    Pop-Location
}
