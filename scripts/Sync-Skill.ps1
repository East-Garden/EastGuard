#requires -Version 7.0
param(
    [string]$StandardRoot = (Join-Path $PSScriptRoot '../../ReadableCodeStandard'),
    [switch]$Check
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$skill = Join-Path $root 'skills/eastguard'
$source = 'https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122'

function Sync-SkillFile([string]$Path, [string]$Content) {
    $target = Join-Path $skill $Path
    if ($Check) {
        $actual = Get-Content -Raw -LiteralPath $target
        if ($actual.Replace("`r`n", "`n") -cne $Content.Replace("`r`n", "`n")) {
            throw "Skill file $Path is out of sync. Review the source and run scripts/Sync-Skill.ps1."
        }
        return
    }

    Set-Content -LiteralPath $target -Value $Content -Encoding utf8NoBOM -NoNewline
}

# Keep both references usable when the installer copies only the skill directory.
$spec = Get-Content -Raw -LiteralPath "$StandardRoot/SPECIFICATION.md"
$spec = $spec.Replace('](en/Review.md)', '](Review.md)').
    Replace('](en/Standard.md)', "]($source/en/Standard.md)").
    Replace('](sv/Standard.md)', "]($source/sv/Standard.md)")
$review = Get-Content -Raw -LiteralPath "$StandardRoot/en/Review.md"
$review = $review.Replace('](Standard.md)', "]($source/en/Standard.md)").
    Replace('](AgentGuide.md)', "]($source/en/AgentGuide.md)").
    Replace('](../sv/', "]($source/sv/")

Sync-SkillFile 'references/SPECIFICATION.md' $spec
Sync-SkillFile 'references/Review.md' $review
Sync-SkillFile 'LICENSE' (Get-Content -Raw -LiteralPath "$root/LICENSE")
