$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

# 1. .serena/project.yml invariants (read_only: true, ignore_all_files_in_gitignore: false)
$serenaPath = Join-Path $repo '.serena/project.yml'
if (Test-Path -LiteralPath $serenaPath) {
    $serena = Get-Content -Raw -Encoding UTF8 $serenaPath
    if ($serena -notmatch '(?m)^read_only:\s*true\b') {
        throw '.serena/project.yml must keep read_only: true (edits go through standard tools for claim hooks).'
    }
    if ($serena -notmatch '(?m)^ignore_all_files_in_gitignore:\s*false\b') {
        throw '.serena/project.yml must keep ignore_all_files_in_gitignore: false (needed to read gitignored .csproj).'
    }
}

# 2. Markdown placement policy (AGENTS.md section 1)
Push-Location $repo
try {
    $trackedMd = & git -c core.quotepath=false ls-files '*.md'
} finally {
    Pop-Location
}
$allowedPattern = '^(AGENTS\.md|CLAUDE\.md|README\.md|PROGRESS\.md|AUDIO-CREDITS\.md|Assets/StreamingAssets/SignData/README\.md|docs/(plans|reports|report|voice|AI)/|Packages/|\.agents/inbox/)'
$rogue = @()
foreach ($md in $trackedMd) {
    if ($md -notmatch $allowedPattern) { $rogue += $md }
}
if ($rogue.Count -gt 0) {
    throw ("Tracked markdown outside allowed paths:`n - " + ($rogue -join "`n - "))
}

# 3. AGENTS.md must not hardcode stale test counts (e.g. '현재 25종')
$agentsPath = Join-Path $repo 'AGENTS.md'
if (Test-Path -LiteralPath $agentsPath) {
    $agents = Get-Content -Raw -Encoding UTF8 $agentsPath
    if ($agents -match '현재\s+\d+종') {
        throw 'AGENTS.md must not hardcode a test count ("현재 N종"); run Tests/*.ps1 dynamically instead.'
    }
}

"PASS: RepoHygiene verified .serena invariants, $($trackedMd.Count) tracked markdown paths, and stale-count guard."
