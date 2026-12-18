#requires -Version 7.0
param([Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$scenario = Join-Path $root "artifacts/verification/$([Guid]::NewGuid().ToString('N'))"
$packages = Join-Path $root 'artifacts/packages'
$cli = Join-Path $root 'src/EastGuard.Cli/bin/Release/net10.0/EastGuard.Cli.dll'
$null = New-Item -ItemType Directory -Path "$scenario/Client","$scenario/Lib"

$originalNaming = $env:EASTGUARD_EXPERIMENTAL_NAMING
Push-Location $scenario
try {
    $env:EASTGUARD_EXPERIMENTAL_NAMING = $null
    Set-Content Directory.Build.props (@'
<Project>
  <ItemGroup>
    <PackageReference Include="EastGuard.Analyzers" Version="{0}" PrivateAssets="all" />
    <AdditionalFiles Include="$(MSBuildThisFileDirectory)Demo.eastguard.graph.xml"
                     Condition="Exists('$(MSBuildThisFileDirectory)Demo.eastguard.graph.xml')" />
  </ItemGroup>
</Project>
'@ -f $Version)
    Set-Content Demo.slnx @'
<Solution>
  <Project Path="Client/Client.csproj" />
  <Project Path="Lib/Lib.csproj" />
</Solution>
'@
    Set-Content Client/Client.csproj @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup><ProjectReference Include="../Lib/Lib.csproj" /></ItemGroup>
</Project>
'@
    Set-Content Lib/Lib.csproj @'
<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup><FrameworkReference Include="Microsoft.AspNetCore.App" /></ItemGroup>
</Project>
'@
    Set-Content roles.json '{"projects":{"Client/Client.csproj":"presentation","Lib/Lib.csproj":"application"}}'
    Set-Content .editorconfig @'
root = true
[*.cs]
csharp_prefer_braces = false
dotnet_diagnostic.EG0007.severity = none
'@
    Set-Content .globalconfig @'
is_global = true
dotnet_diagnostic.EG0131.severity = warning
dotnet_diagnostic.EG0186.severity = warning
dotnet_diagnostic.EG0252.severity = warning
dotnet_diagnostic.EG0310.severity = warning
dotnet_diagnostic.EG0331.severity = warning
dotnet_diagnostic.EG0901.severity = warning
dotnet_diagnostic.EG0902.severity = warning
dotnet_diagnostic.EG0903.severity = warning
'@
    Set-Content Client/Example.cs 'class Example { void Run(bool ok) { if (ok) return; } }'
    Set-Content Client/Calendar.cs @'
namespace Client;
class Calendar
{
    private int _day;
    int Increment(int x) => x - 1;
    int CurrentDay() => ++_day;
    int ComputeValue(int x) => x * x;
}
'@
    Set-Content Client/Review.cs @'
namespace Sample;
public class Review
{
    // TODO clarify why this remains
    public int GetCount()
    {
        int count = 1;

        return count;
    }
}
'@
    Set-Content Lib/Query.cs 'using System.Linq; class Query { object Run(int[] x) => x.Skip(1).ToList(); }'
    Set-Content Lib/Library.cs 'public static class Library { public static int Read() => 1; }'
    Set-Content Client/Consumer.cs 'class Consumer { void Run() => System.Console.WriteLine(Library.Read()); }'
    Set-Content Lib/DetailsPage.razor '<input />'

    dotnet restore Demo.slnx --source $packages --packages ./cache -p:NuGetAudit=false -m:1
    if ($LASTEXITCODE) { throw 'Analyzer package restore failed.' }

    if (!(Test-Path "cache/eastguard.analyzers/$Version/analyzers/dotnet/cs/EastGuard.CodeFixes.dll")) {
        throw 'The analyzer package is missing its IDE quick actions.'
    }

    $analysis = dotnet $cli analyze Demo.slnx --profile roles.json --analyzer-graph Demo.eastguard.graph.xml --no-save --json
    if ($LASTEXITCODE -or !(Test-Path Demo.eastguard.graph.xml)) {
        throw "Analyzer graph export failed. $analysis"
    }

    $output = dotnet build Demo.slnx --no-restore --nologo -m:1 -clp:NoSummary
    $output | Write-Output
    if ($LASTEXITCODE -or ($output -match 'EG0007|EG090[123]|AD0001|CS8032|CS9057')) {
        throw 'Expected analyzer warnings from both projects with the configured severity and style.'
    }

    $expected = @(
        'Example.cs\(1,37\).*EG0004.*csharp_prefer_braces=false'
        'Query.cs\(1,\d+\).*EG0008'
        'Consumer.cs\(1,\d+\).*EG0341'
        'Review.cs\(7,9\).*EG0131'
        'Review.cs\(4,5\).*EG0310'
        'Review.cs\(1,11\).*EG0331'
        'DetailsPage.razor\(1,1\).*EG0252'
        'Client.csproj\(1,1\).*EG0186'
        'Client.csproj\(1,1\).*EG0011.*Client/Client.csproj -> Lib/Lib.csproj'
    )
    foreach ($pattern in $expected) {
        if (!($output -match $pattern)) {
            throw "Missing analyzer warning matching $pattern."
        }
    }

    Set-Content .egconfig '{"experimentalNaming":true}'
    $enabled = dotnet build Client/Client.csproj --no-restore --no-dependencies -t:Rebuild -m:1 -clp:NoSummary
    if ($LASTEXITCODE -or ($enabled -match 'AD0001') -or !($enabled -match 'EG0901.*EXP-NAM-001') -or
        !($enabled -match 'EG0902.*EXP-NAM-002') -or !($enabled -match 'EG0903.*EXP-NAM-003')) {
        throw "Expected all three experimental reviews from the parent .egconfig. $enabled"
    }
    $env:EASTGUARD_EXPERIMENTAL_NAMING = 'false'
    $disabled = dotnet build Client/Client.csproj --no-restore --no-dependencies -t:Rebuild -m:1 -clp:NoSummary
    if ($LASTEXITCODE -or ($disabled -match 'EG090[123]|AD0001') -or !($disabled -match 'EG0004')) {
        throw "Expected the environment to disable only the naming reviews. $disabled"
    }
    Set-Content .egconfig '{"experimentalNaming":false}'
    $env:EASTGUARD_EXPERIMENTAL_NAMING = 'true'
    $session = dotnet build Client/Client.csproj --no-restore --no-dependencies -t:Rebuild -m:1 -clp:NoSummary
    if ($LASTEXITCODE -or ($session -match 'AD0001') -or !($session -match 'EG0901.*EXP-NAM-001')) {
        throw "Expected the environment to enable naming reviews. $session"
    }

    dotnet format analyzers Client/Client.csproj --no-restore --diagnostics EG0004
    if ($LASTEXITCODE -or !(Select-String -Quiet -Path Client/Example.cs -Pattern '^\s*return;')) {
        throw 'Roslyn did not discover and apply the packaged brace fix.'
    }
    dotnet format analyzers Client/Client.csproj --no-restore --diagnostics EG0004 --verify-no-changes
    if ($LASTEXITCODE) { throw 'The packaged brace fix was not idempotent.' }
}
finally {
    $env:EASTGUARD_EXPERIMENTAL_NAMING = $originalNaming
    Pop-Location
}
