#requires -Version 7.0

$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../docs/sources'
$standard = Join-Path $root 'sv/Personlig-kodstandard.md'
$parts = @('Standard-01-12.md', 'Standard-13-23.md', 'Standard-24-38.md')
$english = foreach ($part in $parts) {
    Get-Content -LiteralPath (Join-Path $root "en/$part")
}
$swedish = Get-Content -LiteralPath $standard

& "$PSScriptRoot/Verify-Standard.ps1" -Standard $standard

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

$originalRows = Get-MatrixRows "$root/sv/Regelmatris.md"
$translatedRows = Get-MatrixRows "$root/en/Matrix.md"
if (($originalRows -join '|') -cne ($translatedRows -join '|')) {
    throw 'The initial matrix IDs or classifications differ between editions.'
}

# The standard abbreviates one inclusive range. Both historical matrices spell out all three IDs.
$groups = $headings -notmatch '^Chapter ' -replace '^KF-04, KF-06$', 'KF-04, KF-05, KF-06'
$matrixGroups = $originalRows -replace ' \| [APSM]$', ''
if (($matrixGroups -join '|') -cne ($groups -join '|')) {
    throw 'The historical matrix does not follow the original rule groups.'
}

$items = @(Select-String -LiteralPath "$root/sv/Kodgranskningschecklista.md" -Pattern '^- \[ \] ')
$translatedItems = @(Select-String -LiteralPath "$root/en/Review.md" -Pattern '^- \[ \] ')
if ($items.Count -eq 0 -or $items.Count -ne $translatedItems.Count) {
    throw 'Review checklist item counts differ or the checklist is empty.'
}

$chapters = @($headings -match '^Chapter ').Count
Write-Output "Both editions contain $chapters chapters, $($groups.Count) matrix rows and $($items.Count) checklist items."
