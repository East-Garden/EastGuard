#requires -Version 7.0
$ErrorActionPreference = 'Stop'

function Invoke-VersionGit {
    $output = git @args
    if ($LASTEXITCODE) { throw "Git failed while calculating the package version: $args" }
    return $output
}

if ((Invoke-VersionGit rev-parse --is-shallow-repository) -ne 'false') {
    throw 'Version calculation requires full history and tags.'
}

# Before the first release, use the last manually packaged version.
$props = [xml](Get-Content -Raw -LiteralPath "$PSScriptRoot/../Directory.Build.props")
$base = [version]$props.Project.PropertyGroup.Version
$range = 'HEAD'
$tags = Invoke-VersionGit tag --merged HEAD --sort=-version:refname --list 'v*'
foreach ($tag in $tags) {
    if ($tag -cmatch '^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$') {
        $base = [version]$tag.Substring(1)
        $range = "refs/tags/$tag..HEAD"
        break
    }
}

# NUL separates whole commit messages. Include branch commits and merge subjects.
$log = (Invoke-VersionGit log --format=%B%x00 $range) -join "`n"
$bump = 'none'
foreach ($message in $log.Split([char]0)) {
    $message = $message.Trim()
    if ($message -notmatch '^(?<type>[a-z][a-z0-9-]*)(?:\([^)\r\n]+\))?(?<breaking>!)?: [^\s]') { continue }
    $type = $Matches.type
    if ($Matches.breaking -or $message -cmatch '(?m)^BREAKING[ -]CHANGE: \S') {
        $bump = 'major'
        break
    }
    if ($type -eq 'feat') { $bump = 'minor' }
    if ($bump -eq 'none' -and $type -in 'fix', 'perf') { $bump = 'patch' }
}

$version = switch ($bump) {
    'major' { "$($base.Major + 1).0.0" }
    'minor' { "$($base.Major).$($base.Minor + 1).0" }
    'patch' { "$($base.Major).$($base.Minor).$($base.Build + 1)" }
    default { $base.ToString() }
}
[pscustomobject]@{ Version = $version; Bump = $bump }
