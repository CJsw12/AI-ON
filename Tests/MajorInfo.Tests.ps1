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
Check ($info -match 'static string Intro\(string facultyType\) => "https://www\.mjc\.ac\.kr/faculty/facultyIntro\.do\?facultyType=" \+ facultyType \+ "&facultyContent=01";') 'Department intro URL format changed.'
Check ($info -match 'CollegeGuideUrl = "https://www\.mjc\.ac\.kr/ibuilder\.do\?menu_idx=100"') 'Official college guide URL is missing.'
$card = Get-Content (Join-Path $root 'Assets/Scripts/GameController.MajorInfo.cs') -Raw -Encoding UTF8
Check ($card -match 'MakeQr\(MajorInfo\.CollegeLink\(Stories\.All\[facultyIndex\]\.Name\)\.Url\)') 'Major info QR must resolve the selected department.'
# Departments 명지전문대학 runs open their own 학과소개 page; the others fall back to their 커리어넷 page (Entry.Url).
$college = @{
    '컴퓨터공학과' = 'AiSoftware|컴퓨터공학과|A07'
    '기계공학과' = 'SmartSystems|기계공학과|A02'
    '경영학과' = 'BusinessHumanLife|경영학과|B01'
    '사회복지학과' = 'BusinessHumanLife|사회복지과|B04'
    '체육학과' = 'ArtsHealth|사회체육과|D06'
    '실용음악과' = 'ArtsHealth|실용음악과|D05'
    '시각디자인학과' = 'ArtsHealth|커뮤니케이션디자인과|D03'
    '연극영화과' = 'ArtsHealth|연극영상학과|D07'
}
$direct = [regex]::Matches($info, '\["(?<major>[^"]+)"\] = \((?<faculty>\w+), "(?<name>[^"]+)", Intro\("(?<code>[A-E]\d\d)"\)\)')
Check ($direct.Count -eq $college.Count) "Expected $($college.Count) 명지전문대학 department links, found $($direct.Count)."
foreach ($m in $direct) {
    $want = $college[$m.Groups['major'].Value]
    Check ($null -ne $want) "$($m.Groups['major'].Value) is not a confirmed 명지전문대학 department."
    $got = ($m.Groups['faculty'].Value, $m.Groups['name'].Value, $m.Groups['code'].Value) -join '|'
    Check ($got -eq $want) "$($m.Groups['major'].Value) link changed: $got"
}
$careerOnly = @($names | Where-Object { -not $college.ContainsKey($_) } | Sort-Object)
Check (($careerOnly -join ',') -eq '건축학과,물리학과,미디어커뮤니케이션학과,생명과학과,수학과,스마트시스템공학과,심리학과,화학과') "Unexpected 커리어넷 fallback set: $($careerOnly -join ',')"
Check ($info -match 'Entries\.TryGetValue\(major, out var entry\)\)\s*return \("커리어넷 학과정보 · "[^;]+, entry\.Url\);') 'Departments outside 명지전문대학 must use their 커리어넷 page.'
foreach ($file in 'GameController.ResultQr.cs', 'GameController.Taste.cs') {
    $code = Get-Content (Join-Path $root "Assets/Scripts/$file") -Raw -Encoding UTF8
    Check ($code -match 'MajorInfo\.CollegeLink\((r\.Major|latestDepartment)\)' -and $code -match 'Append\(link\.Url\)') "$file is missing the department-specific college link."
}
Write-Output "PASS major info: $($names.Count) departments and official college QR links."
