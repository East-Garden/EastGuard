#requires -Version 7.0
param(
    [string]$Root = 'artifacts/frozen',
    [string]$Runner = 'experiments/EastGuard.Naming/bin/Release/net10.0/EastGuard.Naming.dll',
    [ValidateSet('all','trials','selected')][string]$Stage = 'all'
)

# Keep the raw predictions and change ledger under the local, ignored measurement directory.
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$destination = Join-Path $Root 'comparisons'
$null = New-Item -ItemType Directory -Force -Path $destination
$variants = @('baseline')
if ($Stage -ne 'selected') {
    $variants += 'All','W1','W2','C1','C2','C1,C2','C3','V0','V1','V2',
        'Current','Preview','Sets','Aggregate','Take','Paths','Trig','Trim','SkipArray','OrderArray',
        'Step','Sign','Parity','Length','LowerBound','Replace','Filter'
}
if ($Stage -ne 'trials') { $variants += 'selected' }

foreach ($split in 'fresh','test','noise','development','calibration','controls') {
    $digest = if ($split -in 'fresh','controls') {
        '0f024e51054fef64581fa4465f307bc44dde307bd8fe6728b0317e8caa11f9a0'
    } else {
        '96cd2dae85eeb505439591ce60491ed6b4410e9bc7520b768975c41f7d4596d7'
    }
    foreach ($variant in $variants) {
        $provider = if ($variant -eq 'baseline') { 'roslyn' } else { 'roslyn-next' }
        $options = @('evaluate',$Root,'--split',$split,'--provider',$provider,'--compiler-only','--json')
        if ($variant -notin 'baseline','selected') { $options += '--changes',$variant }
        $json = dotnet $Runner @options
        if ($LASTEXITCODE -ne 0) { throw "Failed to evaluate $variant on $split." }
        $data = $json | ConvertFrom-Json
        if (!$data.complete -or $data.manifest -cne $digest -or $data.provider -ne $provider -or
            $data.split -ne $split -or !$data.evaluation.cases.Count) {
            throw "Incomplete or unexpected results for $variant on $split."
        }
        $json | Set-Content -LiteralPath "$destination/$variant-$split.json"
    }
    Write-Host "Scored $split on $($variants.Count) revisions."
}
