#requires -Version 7.0
param(
    [string]$Root = 'artifacts/frozen',
    [string]$Runner = 'experiments/EastGuard.Naming/bin/Release/net10.0/EastGuard.Naming.dll',
    [ValidateSet('none','roslyn','roslyn-next','laya','independent','hybrid','unixcoder')]
    [string[]]$Providers = @('none','roslyn','hybrid','laya','independent','unixcoder'),
    [string]$UnixDirectory = 'artifacts/models/unixcoder',
    [string]$LayaDirectory = $env:LAYA_MODEL_DIR,
    [ValidateSet('quality','cost')][string]$Stage = 'quality',
    [switch]$CompilerOnly
)

$ErrorActionPreference = 'Stop'
if ($Stage -eq 'cost' -and $CompilerOnly) { throw 'Cost measurement requires the trusted MSBuild workspace.' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$invariant = [Globalization.CultureInfo]::InvariantCulture

function Invoke-NamingRun([string[]]$Arguments, [string]$Name) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $json = dotnet $Runner @Arguments --json
    $code = $LASTEXITCODE
    $clock.Stop()
    if ($code -ne 0) { throw "$Name failed with exit $code." }
    $report = $json | ConvertFrom-Json
    if (!$report.complete) { throw "$Name incomplete." }
    $json | Set-Content -LiteralPath "$Root/$Name.json"
    $clock.Elapsed.TotalMilliseconds.ToString('F3', $invariant) | Set-Content -LiteralPath "$Root/$Name.ms"
    Write-Host "$Name scored $($report.counts.rescored) in $([int]$clock.Elapsed.TotalMilliseconds) ms"
    return $report
}

foreach ($provider in $Providers) {
    $options = @('--provider', $provider)
    if ($provider -eq 'unixcoder') {
        $options += @('--model-dir', $UnixDirectory)
    }
    elseif ($provider -notin 'none','roslyn','roslyn-next') {
        $options += @('--model-dir', $LayaDirectory, '--threshold', '0.5')
    }

    if ($Stage -eq 'quality') {
        if ($provider -eq 'none') { continue }
        if ($CompilerOnly) { $options += '--compiler-only' }
        $splits = if ($provider -eq 'unixcoder') {
            'calibration','smoke','development','noise','test'
        }
        else {
            'smoke','development','calibration','noise','test'
        }
        foreach ($split in $splits) {
            $arguments = @('evaluate', $Root, '--split', $split) + $options
            $prefix = if ($CompilerOnly) { 'offline-' } else { '' }
            $result = Invoke-NamingRun $arguments "$prefix$provider-$split"
            if ($provider -eq 'unixcoder' -and $split -eq 'calibration') {
                $options += @('--threshold', $result.threshold.ToString('R', $invariant))
            }
        }
        continue
    }

    $base = @('benchmark', $Root) + $options
    foreach ($launch in 1..3) {
        $null = Invoke-NamingRun ($base + @('--size','100')) "$provider-cold-$launch"
    }

    foreach ($size in 10,100,1000) {
        $repeat = if ($size -eq 100) { '20' } else { '0' }
        $result = Invoke-NamingRun ($base + @('--size',"$size",'--repeat',$repeat)) "$provider-bench-$size"
        if ($result.warm.Count -ne [int]$repeat) { throw 'Missing warmed repetitions.' }
    }
}
