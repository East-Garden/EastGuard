#requires -Version 7.0
param(
    [string]$Root = 'artifacts/frozen',
    [ValidateSet('none','roslyn','roslyn-next','laya','independent','hybrid','unixcoder')]
    [string[]]$Providers = @('none','roslyn','hybrid','laya','independent','unixcoder'),
    [switch]$CompilerOnly
)

# Emit only numeric aggregates and model/fixture identifiers. Keep the per-method reports local.
$ErrorActionPreference = 'Stop'
$invariant = [Globalization.CultureInfo]::InvariantCulture

function Get-NamingSample([string]$Name) {
    $data = Get-Content -Raw -LiteralPath "$Root/$Name.json" | ConvertFrom-Json
    if (!$data.complete -or $data.schema -ne 1) { throw "Invalid sample $Name." }
    return $data
}

function Get-NamingDistribution([double[]]$Samples) {
    $values = @($Samples | Sort-Object)
    $middle = [int][Math]::Floor($values.Count / 2)
    $median = ($values[$middle] + $values[$values.Count - 1 - $middle]) / 2
    $p95 = $values[[int][Math]::Ceiling(0.95 * $values.Count) - 1]
    return [ordered]@{ median = [Math]::Round($median, 3); p95 = [Math]::Round($p95, 3) }
}

$baseline = Get-NamingSample 'none-bench-100'
$reference = Get-NamingDistribution $baseline.warm.totalMs
$prefix = if ($CompilerOnly) { 'offline-' } else { '' }
$manifest = $null
foreach ($provider in $Providers) {
    $test = $null
    $quality = [ordered]@{}
    if ($provider -ne 'none') {
        foreach ($split in 'smoke','development','calibration','test','noise') {
            $sample = Get-NamingSample "$prefix$provider-$split"
            if (!$manifest) { $manifest = $sample.manifest }
            if ($sample.manifest -ne $manifest -or $sample.split -ne $split -or $sample.provider -ne $provider) {
                throw 'Fixture manifest, split or provider mismatch.'
            }
            if ($split -eq 'test') { $test = $sample }
            $quality[$split] = $sample.evaluation | Select-Object -ExcludeProperty cases
        }
    }

    $wall = @()
    $cold = foreach ($index in 1..3) {
        $name = "$provider-cold-$index"
        $wall += [double]::Parse((Get-Content "$Root/$name.ms" -Raw), $invariant)
        (Get-NamingSample $name).cold
    }

    $warm = Get-NamingSample "$provider-bench-100"
    if ($warm.warm.Count -lt 20) { throw 'At least 20 one-edit samples are needed.' }
    if ($test -and $test.revision -ne $warm.revision) { throw 'Provider revisions differ.' }
    $distribution = Get-NamingDistribution $warm.warm.totalMs
    $small = (Get-NamingSample "$provider-bench-10").cold
    $large = (Get-NamingSample "$provider-bench-1000").cold
    $all = @($cold) + @($warm.cold) + @($warm.warm) + @($small, $large)
    $residual = foreach ($index in 0..2) { $wall[$index] - $cold[$index].totalMs }

    [pscustomobject][ordered]@{
        provider = $provider
        revision = $warm.revision
        manifest = $test.manifest
        threshold = $test.threshold
        quality = $quality
        coldWallMedianMs = (Get-NamingDistribution $wall).median
        startupAndShutdownMedianMs = (Get-NamingDistribution $residual).median
        coldModelMedianMs = (Get-NamingDistribution $cold.modelLoadMs).median
        coldWorkspaceMedianMs = (Get-NamingDistribution $cold.workspaceMs).median
        warmTotalMs = $distribution
        addedP95Ms = [Math]::Round($distribution.p95 - $reference.p95, 3)
        warmExtractionMs = Get-NamingDistribution $warm.warm.extractionMs
        warmInferenceMs = Get-NamingDistribution $warm.warm.inferenceMs
        warmRescored = @($warm.warm.rescored | Sort-Object -Unique)
        peakMiB = [Math]::Round(($all.peakBytes | Measure-Object -Maximum).Maximum / 1MB, 1)
        workerPeakMiB = [Math]::Round(($all.workerPeakBytes | Measure-Object -Maximum).Maximum / 1MB, 1)
        minTokens = ($all.minTokens | Measure-Object -Minimum).Minimum
        maxTokens = ($all.maxTokens | Measure-Object -Maximum).Maximum
        coldTotal10Ms = [Math]::Round($small.totalMs)
        coldTotal1000Ms = [Math]::Round($large.totalMs)
        rescored10 = $small.rescored
        rescored1000 = $large.rescored
    }
}
