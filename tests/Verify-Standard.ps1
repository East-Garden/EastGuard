#requires -Version 7.0
param(
    [string]$Standard = (Join-Path $HOME '.codex/standards/personlig-kodstandard/1.0/Personlig-kodstandard.md')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$catalog = Get-Content -Raw -LiteralPath "$root/src/EastGuard.Cli/Catalog/Rules.json" | ConvertFrom-Json
$hash = (Get-FileHash -LiteralPath $Standard -Algorithm SHA256).Hash

if ($hash -ne $catalog.sourceSha256) {
    throw 'The standard has changed. Review the rules and exceptions before updating the catalog.'
}

$groups = $catalog.groups
$index = 0
$headings = 0

foreach ($line in Get-Content -LiteralPath $Standard) {
    if ($line -cnotmatch '^### (\p{Lu}+-\d\d.*?) · .+$') { continue }

    $heading = $Matches[1]
    $headings++
    $ids = @([regex]::Matches($heading, '\p{Lu}+-\d{2}').Value)

    # Version 1.0 uses one inclusive range. Other grouped headings list individual IDs.
    if (($ids -join ',') -ceq 'KF-04,KF-06') {
        $ids = @('KF-04', 'KF-05', 'KF-06')
    }

    # The two formatting headings have approved ID-level interpretations.
    $split = ($ids -join ',') -in 'FMT-06,FMT-07','FMT-08,FMT-09'
    $expectedGroups = if ($split) { $ids } else { $ids -join ',' }
    foreach ($expected in $expectedGroups) {
        $group = $groups[$index]
        if (($group.ids -join ',') -cne $expected) {
            throw "The rule catalog does not match $expected."
        }

        if ([string]::IsNullOrWhiteSpace($group.title)) {
            throw "Missing English title for $expected."
        }

        $index++
    }
}

if ($index -ne $groups.Count) { throw 'The rule group counts differ.' }
$ids = @($groups.ids)
if (($ids | Sort-Object -Unique).Count -ne $ids.Count) { throw 'Duplicate rule ID.' }

Write-Output "Verified $headings headings, $index groups and $($ids.Count) unique IDs against standard $($catalog.standard)."
$groups | Group-Object classification | Sort-Object Name | ForEach-Object {
    Write-Output "$($_.Name)  $($_.Group.ids.Count)"
}
