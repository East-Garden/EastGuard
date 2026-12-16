#requires -Version 7.0
param(
    [string]$Root = 'artifacts/frozen',
    [string[]]$Variants = @('baseline','All','W1','W2','C1','C2','C1,C2','C3','V0','V1','V2',
        'Current','Preview','Sets','Aggregate','Take','Paths','Trig','Trim','SkipArray','OrderArray',
        'Step','Sign','Parity','Length','LowerBound','Replace','Filter','selected')
)

$ErrorActionPreference = 'Stop'
$folder = Join-Path $Root 'comparisons'
$changes = [Collections.Generic.List[object]]::new()
$rules = [ordered]@{ Write = 'EXP-NAM-002'; Contradiction = 'EXP-NAM-001'; Vague = 'EXP-NAM-003' }
$revisions = @{}

function Read-Comparison([string]$Variant, [string]$Split) {
    $data = Get-Content -Raw -LiteralPath "$folder/$Variant-$Split.json" | ConvertFrom-Json
    $provider = if ($Variant -eq 'baseline') { 'roslyn' } else { 'roslyn-next' }
    if (!$data.complete -or $data.provider -ne $provider -or $data.split -ne $Split -or
        $data.manifest -cne $digest -or $data.evaluation.cases.Count -ne $key.Count -or
        ($revisions.ContainsKey($Variant) -and $revisions[$Variant] -cne $data.revision)) {
        throw "Inconsistent revision, split or manifest for $Variant on $Split."
    }
    $revisions[$Variant] = $data.revision
    return $data
}

function Get-ComparisonIndex($Data) {
    $index = @{}
    foreach ($case in $Data.evaluation.cases) {
        $answer = $key[$case.id]
        if (!$answer -or $answer.Expected -cne $case.expected -or $answer.Ambiguous -ne $case.ambiguous) {
            throw 'Unexpected case or label.'
        }
        $index.Add($case.id, $case)
    }
    return $index
}

$summary = foreach ($split in 'fresh','test','noise','development','calibration','controls') {
    $fresh = $split -in 'fresh','controls'
    $suite = if ($fresh) { 'naming-fresh' } else { 'naming' }
    $digest = if ($fresh) {
        '0f024e51054fef64581fa4465f307bc44dde307bd8fe6728b0317e8caa11f9a0'
    } else {
        '96cd2dae85eeb505439591ce60491ed6b4410e9bc7520b768975c41f7d4596d7'
    }
    $key = @{}
    $answers = Get-Content -Raw -LiteralPath "$PSScriptRoot/../experiments/fixtures/$suite/key.json" | ConvertFrom-Json
    foreach ($answer in $answers) {
        if ($answer.Split -eq $split) { $key.Add($answer.Id, $answer) }
    }
    $baseline = Get-ComparisonIndex (Read-Comparison 'baseline' $split)
    foreach ($variant in $Variants) {
        $sample = Read-Comparison $variant $split
        $index = Get-ComparisonIndex $sample
        $references = @{ baseline = $baseline }
        if ($variant -eq 'C1,C2') { $references.C1 = Get-ComparisonIndex (Read-Comparison 'C1' $split) }
        foreach ($reference in $references.Keys) {
            $before = $references[$reference]
            $start = $changes.Count
            foreach ($id in $index.Keys) {
                $case = $index[$id]
                if ($case.roslyn -cne $baseline[$id].predicted) { throw 'Baseline prediction changed.' }
                $old = $before[$id].predicted
                $new = $case.predicted
                if ($old -ceq $new) { continue }

                # A switch of primary rule creates two events, including a false review for a wrong label.
                foreach ($name in $rules.Keys) {
                    if ($new -ne $name -and $old -ne $name) { continue }
                    $event = if ($case.ambiguous) { 'unresolved' }
                        elseif ($case.expected -eq $name) { if ($new -eq $name) { 'addedTrue' } else { 'lostTrue' } }
                        elseif ($new -eq $name) { 'addedFalse' } else { 'removedFalse' }
                    $changes.Add([pscustomobject]@{
                        split = $split; variant = $variant; reference = $reference; rule = $rules[$name]
                        family = $key[$id].Family; id = $id; before = $old; after = $new; event = $event
                        pattern = $case.change; evidenceMatched = $case.evidenceMatched
                    })
                }
            }

            $events = $changes.GetRange($start, $changes.Count - $start)
            foreach ($rule in $rules.Values) {
                $score = $sample.evaluation.results.$rule
                $row = [ordered]@{
                    split = $split; variant = $variant; reference = $reference; rule = $rule
                    tp = $score.tp; fp = $score.fp; fn = $score.fn; tn = $score.tn
                    precision = $score.precision; recall = $score.recall; falsePer100 = $score.falsePer100
                    evidenceMismatches = @($index.Values.Where({
                        !$_.ambiguous -and !$_.evidenceMatched -and $rules[$_.predicted] -eq $rule
                    })).Count
                }
                foreach ($kind in 'addedTrue','lostTrue','addedFalse','removedFalse','unresolved') {
                    $hits = @($events.Where({ $_.rule -eq $rule -and $_.event -eq $kind }))
                    $row[$kind] = $hits.Count
                    $row[$kind + 'Families'] = @($hits.family | Sort-Object -Unique).Count
                    if ($reference -eq 'baseline' -and $kind -ne 'unresolved' -and $hits.Count -ne $score.$kind) {
                        throw 'Paired events disagree with rule metrics.'
                    }
                }
                [pscustomobject]$row
            }
        }
    }
}

$changes | Sort-Object split,variant,reference,rule,family,id | Export-Csv "$folder/changes.csv"
$summary | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$folder/summary.json"
$summary
