#requires -Version 7.0

param(
    [string]$StandardRoot = (Join-Path $PSScriptRoot '../../ReadableCodeStandard')
)

$ErrorActionPreference = 'Stop'
$history = Join-Path $PSScriptRoot '../docs/sources'
$standard = Join-Path $StandardRoot 'sv/Standard.md'
if (!(Test-Path -LiteralPath $standard -PathType Leaf)) {
    throw 'Missing ReadableCodeStandard checkout. See docs/Development.md or supply -StandardRoot.'
}
$parts = @('Standard-01-12.md', 'Standard-13-23.md', 'Standard-24-38.md')
$english = foreach ($part in $parts) {
    Get-Content -LiteralPath (Join-Path $StandardRoot "en/$part")
}
$swedish = Get-Content -LiteralPath $standard

& "$PSScriptRoot/Verify-Standard.ps1" -Standard $standard
& "$PSScriptRoot/../scripts/Sync-Skill.ps1" -StandardRoot $StandardRoot -Check

function Get-SourceHeadings([string[]]$Lines) {
    foreach ($line in $Lines) {
        if ($line -cmatch '^## (\d+)\. ') {
            "Chapter $($Matches[1])"
        }
        elseif ($line -cmatch '^### (\p{Lu}+-\d{2}.*?) · .+$') {
            [regex]::Matches($Matches[1], '\p{Lu}+-\d{2}').Value -join ', '
        }
    }
}

function Get-MatrixRows([string]$Path) {
    foreach ($line in Get-Content -LiteralPath $Path) {
        if ($line -cmatch '^\| (\p{Lu}+-\d{2}.*?) \| ([APSM]) \| ') {
            "$($Matches[1]) | $($Matches[2])"
        }
    }
}

$headings = Get-SourceHeadings $swedish
$translated = Get-SourceHeadings $english
if (($translated -join '|') -cne ($headings -join '|')) {
    throw 'The chapter or rule sequence differs between the two editions.'
}

$specification = Get-Content -LiteralPath "$StandardRoot/SPECIFICATION.md"
$groups = $headings -notmatch '^Chapter ' -replace '^KF-04, KF-06$', 'KF-04, KF-05, KF-06'
$expectedIds = $groups -split ', '
$clauses = Get-SourceHeadings $specification
$ids = $specification -cmatch '^### ' -replace '^### ', ''
if (($ids -join '|') -cne ($expectedIds -join '|') -or
    ($clauses -join '|') -cne (($headings -match '^Chapter ') -join '|')) {
    throw 'The formal specification differs from the guide in chapter or rule order.'
}

$originalRows = Get-MatrixRows "$history/sv/Regelmatris.md"
$translatedRows = Get-MatrixRows "$history/en/Matrix.md"
if (($originalRows -join '|') -cne ($translatedRows -join '|')) {
    throw 'The initial matrix IDs or classifications differ between editions.'
}

$matrixGroups = $originalRows -replace ' \| [APSM]$', ''
if (($matrixGroups -join '|') -cne ($groups -join '|')) {
    throw 'The historical matrix does not follow the original rule groups.'
}

$items = @(Select-String -LiteralPath "$StandardRoot/sv/Kodgranskningschecklista.md" -Pattern '^- \[ \] ')
$translatedItems = @(Select-String -LiteralPath "$StandardRoot/en/Review.md" -Pattern '^- \[ \] ')
if ($items.Count -eq 0 -or $items.Count -ne $translatedItems.Count) {
    throw 'Review checklist item counts differ or the checklist is empty.'
}

$chapters = @($headings -match '^Chapter ').Count
Write-Output "Verified the specification and guides with $chapters chapters, $($groups.Count) matrix rows and $($items.Count) checklist items."
