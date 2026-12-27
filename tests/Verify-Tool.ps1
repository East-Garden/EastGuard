#requires -Version 7.0
param([string]$Version)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$scenario = Join-Path $root "artifacts/verification/$([Guid]::NewGuid().ToString('N'))"
$packages = Join-Path $root 'artifacts/packages'
$tools = Join-Path $scenario 'tools'
$tool = Join-Path $tools 'eastguard'
$store = Join-Path $scenario 'runs'
$null = New-Item -ItemType Directory -Path "$scenario/Client","$scenario/Lib"

function Invoke-EastGuardVerification {
    param([string[]]$Arguments, [int]$ExpectedExit = 0)

    $lines = & $tool @Arguments --store $store --json
    if ($LASTEXITCODE -ne $ExpectedExit) {
        throw "$Arguments returned $LASTEXITCODE, expected $ExpectedExit. $lines"
    }

    return ($lines | ConvertFrom-Json)
}

$originalNaming = $env:EASTGUARD_EXPERIMENTAL_NAMING
Push-Location $scenario
try {
    $env:EASTGUARD_EXPERIMENTAL_NAMING = $null
    $selection = @()
    if ($Version) { $selection = @('--version', $Version) }
    dotnet tool install EastGuard.Cli --tool-path $tools --source $packages @selection
    if ($LASTEXITCODE) { throw 'Local installation failed.' }

    $info = & $tool --version --json | ConvertFrom-Json
    if ($LASTEXITCODE -or !$info.canUpdate -or !$info.version -or ($Version -and $info.version -ne $Version)) {
        throw 'Expected an updatable tool with the packaged version.'
    }

    $rules = & $tool rules --banner-mode full --banner-aspect-ratio 2.2 --json | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0 -or !$rules.groups) { throw 'Expected a clean JSON rule catalog.' }
    $redirected = & $tool rules --banner-mode full
    if ($LASTEXITCODE -ne 0 -or $redirected[0] -notlike 'Standard *') {
        throw 'Expected the redirected report to begin without a banner.'
    }

    Set-Content Directory.Build.props '<Project />'
    Set-Content Demo.slnx @'
<Solution>
  <Project Path="Client/Client.csproj" />
  <Project Path="Lib/Lib.csproj" />
</Solution>
'@
    Set-Content Lib/Lib.csproj @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
</Project>
'@
    Set-Content Client/Client.csproj @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net10.0;net10.0-windows</TargetFrameworks>
  </PropertyGroup>
  <ItemGroup><ProjectReference Include="../Lib/Lib.csproj" /></ItemGroup>
</Project>
'@
    Set-Content Lib/Source.cs 'namespace Library; public static class Source { public static int[] Data => [1]; }'
    Set-Content Client/Consumer.cs @'
using System.Linq;
using Library;

namespace Example
{
    class Consumer
    {
        public static int Increment(int value) => value - 1;

        public void Run()
        {
#if WINDOWS
            if (true) return;
#endif
            var result = Source.Data.Where(x => x > 0).ToList();
        }
    }
}
'@
    Set-Content Client/Builder.g.cs 'class Generated { void M() { void Local() { } } }'
    Set-Content .editorconfig @'
root = true
[*.cs]
csharp_prefer_braces = false:suggestion
csharp_style_namespace_declarations = block_scoped
'@
    dotnet restore Demo.slnx --source $packages -p:NuGetAudit=false -m:1
    if ($LASTEXITCODE) { throw 'Could not prepare the test projects.' }

    $first = Invoke-EastGuardVerification @('analyze','--full','--report','scan.html')
    if ($first.alignment.files.Count -ne 2 -or $first.alignment.failed -ne 1 -or
        $first.alignment.score -ge 100 -or !(Select-String -Quiet -Path scan.html -Pattern 'EastGuard readability score')) {
        throw 'Expected an interactive report and one scored failure across both client variants.'
    }
    if (Test-Path Demo.slnx.egsettings.json) { throw 'JSON analysis created a profile without consent.' }
    if (Test-Path "$store/eastguard-report.html") { throw 'Explicit output also wrote a default report.' }
    if (!$first.complete -or $first.projects.Count -ne 3 -or $first.documents -ne 3 -or
        ($first.coverage | Where-Object rule -eq "STR-03").reviews -ne 2 -or
        ($first.coverage | Where-Object rule -eq "FL-02").reviews -ne 1 -or $first.violations -ne 2 -or $first.cacheHits) {
        throw "Unexpected project variants, generated code or style results. $($first | ConvertTo-Json -Depth 4)"
    }

    $detail = Invoke-EastGuardVerification @('show','--project','Client','--symbol','Consumer.Run','--rule','EG0008')
    if ($detail.matched -ne 2) { throw 'Semantic filtering returned an unexpected result.' }

    $summary = & $tool analyze --store $store --no-save --no-open
    if ($LASTEXITCODE -or !($summary -like 'Interactive report written to *') -or
        !(Select-String -Quiet -Path "$store/eastguard-report.html" -Pattern 'Demo.slnx')) {
        throw 'Expected a default HTML report for the discovered solution.'
    }

    $warm = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    if ($warm.cacheHits -ne 3) { throw 'Expected reuse of unchanged syntax.' }
    if ($warm.experimentalNaming -or ($warm.coverage.rule -like 'EXP-*')) {
        throw 'Naming reviews must be disabled by default.'
    }

    $naming = Invoke-EastGuardVerification @('analyze','Demo.slnx','--experimental-naming')
    $reviews = Invoke-EastGuardVerification @('show','--rule','EXP-NAM-001')
    if ($naming.cacheHits -ne 3 -or $naming.checkedExperimentalRules -ne 3 -or
        $naming.checkedRules -ne $warm.checkedRules -or $reviews.matched -ne 2 -or
        $reviews.findings[0].id -ne 'EG0901' -or $reviews.findings[0].kind -ne 'review' -or
        !$reviews.findings[0].evidence) {
        throw 'Expected a separate review with evidence for each target framework.'
    }
    Set-Content .egconfig '{"experimentalNaming":true}'
    $configured = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    if (!$configured.experimentalNaming -or $configured.reviews -ne $naming.reviews) {
        throw 'The .egconfig file did not enable naming reviews.'
    }
    Set-Content .egconfig '{"experimentalNaming":false}'
    $staleNaming = Invoke-EastGuardVerification @('show','--rule','EG0901')
    if ($staleNaming.freshness -ne 'stale' -or $staleNaming.matched -ne 2) {
        throw 'Changing .egconfig must invalidate freshness and preserve the saved reviews.'
    }
    $env:EASTGUARD_EXPERIMENTAL_NAMING = 'true'
    $session = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    $off = Invoke-EastGuardVerification @('analyze','Demo.slnx','--no-experimental-naming')
    if (!$session.experimentalNaming -or $session.reviews -ne $naming.reviews -or
        $off.experimentalNaming -or $off.reviews -ne $warm.reviews) {
        throw 'Expected command line, environment and file precedence.'
    }
    $env:EASTGUARD_EXPERIMENTAL_NAMING = $null
    Set-Content .egconfig '{"experimentalNaming":"perhaps"}'
    $badConfig = Invoke-EastGuardVerification @('analyze','Demo.slnx') 2
    if ($badConfig.complete -or !($badConfig.issues -match 'experimentalNaming')) {
        throw 'Malformed naming settings must fail the analysis.'
    }
    # PowerShell treats dotfiles as hidden on Unix.
    Remove-Item -LiteralPath .egconfig -Force

    Set-Content roles.json '{"projects":{"Client/Client.csproj":"presentation","Lib/Lib.csproj":"application"}}'
    $profiled = Invoke-EastGuardVerification @('analyze','Demo.slnx','--profile','roles.json')
    $graph = $profiled.coverage | Where-Object rule -eq 'ARK-02'
    if ($graph.projects -ne 2 -or $graph.violations -ne 2) { throw 'Unexpected reference graph.' }
    Copy-Item roles.json Demo.slnx.egsettings.json
    $autoProfiled = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    $autoGraph = $autoProfiled.coverage | Where-Object rule -eq 'ARK-02'
    if ($autoGraph.projects -ne 2 -or $autoGraph.violations -ne 2) { throw 'Default profile was ignored.' }
    Move-Item -LiteralPath Demo.slnx.egsettings.json -Destination Demo.slnx.egsettings
    $shortProfiled = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    $shortGraph = $shortProfiled.coverage | Where-Object rule -eq 'ARK-02'
    if ($shortGraph.projects -ne 2 -or $shortGraph.violations -ne 2) { throw 'Short profile suffix was ignored.' }
    $null = Invoke-EastGuardVerification @('analyze','Demo.slnx','--profile','roles.json')
    Set-Content roles.json '{"projects":{"Client/Client.csproj":"presentation"}}'
    $staleProfile = Invoke-EastGuardVerification @('show')
    if ($staleProfile.freshness -ne 'stale') { throw 'Changed profile reported as current.' }
    $invalid = Invoke-EastGuardVerification @('analyze','Demo.slnx','--profile','roles.json') 2
    if (!($invalid.issues -match 'Missing project role')) { throw 'Missing profile entry was ignored.' }
    Remove-Item -LiteralPath Demo.slnx.egsettings
    $null = Invoke-EastGuardVerification @('analyze','Demo.slnx')

    # Only the dependency changes. The unchanged client code now binds to instance methods.
    Set-Content Lib/Source.cs @'
namespace Library;
public static class Source { public static Item Data => new Item(); }
public class Item
{
    public Item Where(System.Func<int, bool> predicate) => this;
    public Item ToList() => this;
}
'@
    $stale = Invoke-EastGuardVerification @('show')
    if ($stale.freshness -ne 'stale') { throw 'A changed dependency failed to mark the run as stale.' }

    $changed = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    $fresh = Invoke-EastGuardVerification @('analyze','Demo.slnx','--full')
    if ($changed.cacheHits -ne 2 -or $changed.violations -ne 0 -or ($changed.coverage | Where-Object rule -eq "STR-03").reviews -ne 2 -or
        ($changed.coverage | Where-Object rule -eq "FL-02").reviews -ne 1 -or
        ($changed.coverage | ConvertTo-Json) -ne ($fresh.coverage | ConvertTo-Json)) {
        throw 'Incorrect cache reuse after a dependency changed.'
    }

    Set-Content Client/Added.cs 'class NewType { }'
    (Get-Item Client/Added.cs).LastWriteTimeUtc = [datetime]::UtcNow.AddDays(-2)
    $stale = Invoke-EastGuardVerification @('show')
    if ($stale.freshness -ne 'stale') { throw 'History missed a new file.' }
    $added = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    if ($added.violations -ne 2) { throw 'The new file is missing.' }
    Rename-Item -LiteralPath 'Client/Added.cs' -NewName 'Added.txt'
    $removed = Invoke-EastGuardVerification @('analyze','Demo.slnx')
    if ($removed.violations -ne 0) { throw 'A removed file still appears in the results.' }

    dotnet new sln --name Classic --format sln --no-update-check
    if ($LASTEXITCODE) { throw 'Could not create the .sln file.' }
    dotnet sln Classic.sln add Client/Client.csproj Lib/Lib.csproj
    if ($LASTEXITCODE) { throw 'Could not add projects to the .sln file.' }
    $classic = Invoke-EastGuardVerification @('analyze','Classic.sln')
    if ($classic.documents -ne 3 -or ($classic.coverage | Where-Object rule -eq "STR-03").reviews -ne 2 -or
        ($classic.coverage | Where-Object rule -eq "FL-02").reviews -ne 1) { throw 'Unexpected .sln results.' }

    Set-Content Lib/Source.cs 'namespace Library; public class Broken { Unknown value; }'
    Push-Location Lib
    try {
        $broken = Invoke-EastGuardVerification @('analyze') 2
    }
    finally {
        Pop-Location
    }

    if ($broken.complete -or !($broken.issues -match 'CS0246')) {
        throw 'A missing type must mark the analysis as incomplete.'
    }

    Set-Content Missing.slnx '<Solution><Project Path="Missing.csproj" /></Solution>'
    $missing = Invoke-EastGuardVerification @('analyze','Missing.slnx') 2
    $last = Invoke-EastGuardVerification @('show') 2
    if ($missing.complete -or !$missing.issues -or $last.id -ne $missing.id) {
        throw 'History failed to reflect the solution load failure.'
    }

    $null = New-Item -ItemType Directory -Path Unrestored
    Set-Content Unrestored/Code.cs 'namespace N; public class C { }'
    Set-Content Unrestored/Test.csproj @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup><PackageReference Include="NonexistentExampleDependency" Version="9.0.0" /></ItemGroup>
</Project>
'@
    $unrestored = Invoke-EastGuardVerification @('analyze','Unrestored/Test.csproj') 2
    if ($unrestored.complete -or !($unrestored.issues -match 'project.assets.json')) {
        throw 'Missing package restore must mark the analysis as incomplete.'
    }

    Copy-Item Unrestored/Code.cs Lib/Source.cs -Force
    Copy-Item Unrestored/Test.csproj Lib/Lib.csproj -Force
    $obsolete = Invoke-EastGuardVerification @('analyze','Lib/Lib.csproj') 2
    if ($obsolete.complete -or !($obsolete.issues -match 'NonexistentExampleDependency')) {
        throw 'Expected detection of an outdated restore with a missing direct dependency.'
    }

    # Keep compiler warning policies intact while honoring project-specific suppressors.
    $null = New-Item -ItemType Directory -Path WarningPolicy,Components
    Set-Content WarningPolicy/Policy.csproj @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  <ItemGroup>
    <Reference Include="Microsoft.CodeAnalysis" HintPath="$(MSBuildToolsPath)/Roslyn/bincore/Microsoft.CodeAnalysis.dll" />
  </ItemGroup>
</Project>
'@
    Set-Content WarningPolicy/Policy.cs @'
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Policy;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class WarningPolicy : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor Descriptor =
        new("TEST001", "CS8618", "The test framework sets this property.");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [Descriptor];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            context.ReportSuppression(Suppression.Create(Descriptor, diagnostic));
        }
    }
}
'@
    dotnet build WarningPolicy/Policy.csproj --source $packages -p:NuGetAudit=false -m:1 -v:q
    if ($LASTEXITCODE) { throw 'Could not compile the test suppressor.' }

    Set-Content Components/Components.csproj @'
<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <WarningsAsErrors>nullable</WarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <Analyzer Include="../WarningPolicy/bin/Debug/net10.0/Policy.dll" />
  </ItemGroup>
</Project>
'@
    Set-Content Components/Card.razor '<p>@Caption</p>'
    Set-Content Components/Card.razor.cs @'
namespace Components;

public partial class Card
{
    public string Caption { get; set; }

    protected override void OnInitialized()
    {
    }
}
'@
    dotnet restore Components/Components.csproj --source $packages -p:NuGetAudit=false -m:1
    if ($LASTEXITCODE) { throw 'Could not restore the synthetic component.' }
    $component = Invoke-EastGuardVerification @('analyze','Components/Components.csproj')
    if (!$component.complete -or $component.documents -ne 2 -or
        ($component.coverage | Where-Object rule -eq "BLZ-06").reviews -ne 1) { throw 'Razor or suppression failed.' }
    Set-Content Components/Card.razor '<strong>@Caption</strong>'
    $markup = Invoke-EastGuardVerification @('show')
    if ($markup.freshness -ne 'stale') { throw 'Changes to generator inputs should invalidate history.' }
    $project = Get-Content Components/Components.csproj | Where-Object { $_ -notmatch '<Analyzer ' }
    Set-Content Components/Components.csproj $project
    $unsuppressed = Invoke-EastGuardVerification @('analyze','Components/Components.csproj') 2
    if (!($unsuppressed.issues -match 'CS8618')) { throw 'Unexpected loss of compiler errors.' }

    Set-Content Formatting.cs @'
namespace Sample;

public class Work
{
    public int[] Read(int state)
    {
        int[] values = [1, 2,];

        switch (state)
        {
            case 1:
                Save();
                return values;
            default:
            {
                Save();
                return values;
            }
        }
    }

    private static void Save()
    {
    }
}
'@
    $formatted = Invoke-EastGuardVerification @('analyze','Formatting.cs')
    if ($formatted.violations -ne 2) { throw 'Expected two formatting violations.' }
    foreach ($rule in 'FMT-07','FMT-09') {
        $selection = Invoke-EastGuardVerification @('show','--rule',$rule)
        if ($selection.matched -ne 1 -or $selection.findings[0].rule -ne $rule) {
            throw "Unexpected diagnostic for $rule."
        }
    }

    Write-Output "Verified package, targets, filtering, rebinding, input selection, formatting and Razor in $scenario"
}
finally {
    $env:EASTGUARD_EXPERIMENTAL_NAMING = $originalNaming
    Pop-Location
}
