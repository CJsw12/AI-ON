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
    # Every entry retains its individual source for the general curriculum information.
    Check ($body -match 'Source = Career \+ " · [^"]+"') "$name has no 커리어넷 source."
    $seq = [regex]::Match($body, 'Url = Page\((\d+)\)')
    Check $seq.Success "$name has no 커리어넷 page."
    Check (-not $seqs.ContainsKey($seq.Groups[1].Value)) "$name reuses the page of $($seqs[$seq.Groups[1].Value])."
    $seqs[$seq.Groups[1].Value] = $name
}
Check ($info -match 'static string Page\(int seq\) => "https://www\.career\.go\.kr/cloud/w/major/uView\?seq=" \+ seq;') 'Page URL format changed.'
$game = Get-Content (Join-Path $root 'Assets/Scripts/GameController.cs') -Raw -Encoding UTF8
Check ($game -match 'OpenMajorInfo\(faculty\)' -and $game -match 'if \(majorInfoOpen\) \{ DrawMajorInfo\(\); return; \}') 'Major info card is not reachable from the game.'
Check ($info -match 'CollegeAdmissionsUrl = "https://ipsi\.mjc\.ac\.kr/ibuilder\.do\?menu_idx=100"') 'Official college admissions URL is missing.'
$card = Get-Content (Join-Path $root 'Assets/Scripts/GameController.MajorInfo.cs') -Raw -Encoding UTF8
Check ($card -match 'MakeQr\(MajorInfo\.CollegeLink\(Stories\.All\[facultyIndex\]\.Name\)\.Url\)') 'Major info QR must resolve the selected department.'
$direct = [regex]::Matches($info, '\["(?<major>[^"]+)"\] = \("[^"]+", "(?<url>https://[a-z0-9]+\.mjc\.ac\.kr/ibuilder\.do\?menu_idx=\d+)"\)')
Check ($direct.Count -eq 12) 'Expected twelve confirmed department introduction links.'
$mapped = @($direct | ForEach-Object { $_.Groups['major'].Value })
Check (($names | Where-Object { $_ -notin $mapped } | Sort-Object) -join ',' -eq '물리학과,생명과학과,수학과,화학과') 'Unexpected majors using the admissions fallback.'
Check ($info -match '\["컴퓨터공학과"\] = \("컴퓨터공학과", "https://mjcs\.mjc\.ac\.kr/ibuilder\.do\?menu_idx=794"') 'Computer engineering must use its introduction page.'
foreach ($file in 'GameController.ResultQr.cs', 'GameController.Taste.cs') {
    $code = Get-Content (Join-Path $root "Assets/Scripts/$file") -Raw -Encoding UTF8
    Check ($code -match 'MajorInfo\.CollegeLink\((r\.Major|latestDepartment)\)' -and $code -match 'Append\(link\.Url\)') "$file is missing the department-specific college link."
}
Write-Output "PASS major info: $($names.Count) departments and official college QR links."
