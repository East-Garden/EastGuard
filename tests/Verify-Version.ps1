#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot '../scripts/Get-PackageVersion.ps1'
$repo = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()))

function Invoke-TestGit {
    git @args
    if ($LASTEXITCODE) { throw "Git fixture failed: $args" }
}

function Assert-Version([string]$Version, [string]$Bump) {
    $result = & $script
    if ($result.Version -ne $Version -or $result.Bump -ne $Bump) {
        throw "Expected $Version ($Bump), got $result."
    }
}

Push-Location $repo
try {
    Invoke-TestGit init -q -b main
    Invoke-TestGit config user.name 'Version Test'
    Invoke-TestGit config user.email 'test@example.invalid'
    Invoke-TestGit config commit.gpgsign false
    Invoke-TestGit config tag.gpgsign false
    Invoke-TestGit commit -q --allow-empty -m 'docs: describe setup' -m 'feat: example in body'
    Assert-Version '0.2.0' 'none'
    Invoke-TestGit commit -q --allow-empty -m 'fix(cli): handle missing inputs'
    Assert-Version '0.2.1' 'patch'
    Invoke-TestGit tag v0.2.1
    Assert-Version '0.2.1' 'none'
    Invoke-TestGit commit -q --allow-empty -m 'perf: reduce allocations'
    Assert-Version '0.2.2' 'patch'
    Invoke-TestGit switch -q -c feature/example
    Invoke-TestGit commit -q --allow-empty -m 'feat(cli): add a filter'
    Invoke-TestGit tag v9.0.0-rc.1
    Invoke-TestGit switch -q main
    Invoke-TestGit merge -q --no-ff feature/example -m 'Merge pull request'
    Assert-Version '0.3.0' 'minor'
    Invoke-TestGit commit -q --allow-empty -m 'refactor(api)!: remove a parameter'
    Assert-Version '1.0.0' 'major'
    Invoke-TestGit tag -a v1.0.0 -m 'Release'
    Invoke-TestGit commit -q --allow-empty -m 'ci: update workflow'
    Assert-Version '1.0.0' 'none'
    Invoke-TestGit commit -q --allow-empty -m 'fix: remove legacy output' -m 'BREAKING CHANGE: use JSON'
    Assert-Version '2.0.0' 'major'
    Write-Output 'Verified release boundaries, merge history and Conventional Commit precedence.'
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $repo.FullName -Recurse -Force
}
