$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
function Check([bool]$ok, [string]$message) { if (!$ok) { throw $message } }

$info = Get-Content (Join-Path $root 'Assets/Scripts/MajorInfo.cs') -Raw -Encoding UTF8
$names = @()
foreach ($file in Get-ChildItem (Join-Path $root 'Assets/Scripts/Stories') -Recurse -Filter '*Story.cs') {
    $text = Get-Content $file.FullName -Raw -Encoding UTF8
    $m = [regex]::Match($text, 'College = "[^"]+", Name = "([^"]+)"')
    if ($m.Success) { $names += $m.Groups[1].Value }
}
Check ($names.Count -ge 16) "Expected at least 16 departments, found $($names.Count)."
$seqs = @{}
foreach ($name in $names) {
    $m = [regex]::Match($info, '\["' + [regex]::Escape($name) + '"\] = new Entry \{(?<body>.*?Search = "[^"]*")\s*\}', 'Singleline')
    Check $m.Success "MajorInfo has no entry for $name."
    $body = $m.Groups['body'].Value
    foreach ($field in 'Summary', 'Courses', 'Licenses', 'Careers', 'HighSchool', 'FitFor', 'Search') { Check ($body -match "$field = `"[^`"]{4,}") "$name is missing $field." }
    # Every entry names its official source and links to a 커리어넷 학과 page (the QR code).
    Check ($body -match 'Source = Career \+ " · [^"]+"') "$name has no 커리어넷 source."
    $seq = [regex]::Match($body, 'Url = Page\((\d+)\)')
    Check $seq.Success "$name has no 커리어넷 page."
    Check (-not $seqs.ContainsKey($seq.Groups[1].Value)) "$name reuses the page of $($seqs[$seq.Groups[1].Value])."
    $seqs[$seq.Groups[1].Value] = $name
}
Check ($info -match 'static string Page\(int seq\) => "https://www\.career\.go\.kr/cloud/w/major/uView\?seq=" \+ seq;') 'Page URL format changed.'
$game = Get-Content (Join-Path $root 'Assets/Scripts/GameController.cs') -Raw -Encoding UTF8
Check ($game -match 'OpenMajorInfo\(faculty\)' -and $game -match 'if \(majorInfoOpen\) \{ DrawMajorInfo\(\); return; \}') 'Major info card is not reachable from the game.'
Write-Output "PASS major info: $($names.Count) departments with courses, licences, careers, subjects, fit and a 커리어넷 source/QR."
