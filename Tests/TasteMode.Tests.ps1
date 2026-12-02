$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
function Check([bool]$ok, [string]$message) { if (!$ok) { throw $message } }
function Src($name) { Get-Content (Join-Path $root "Assets/Scripts/$name") -Raw -Encoding UTF8 }

$taste = Src 'GameController.Taste.cs'
$qr = Src 'GameController.ResultQr.cs'
$game = Src 'GameController.cs'
$menus = Src 'GameMenus.cs'
$fit = Src 'GameController.FitReport.cs'

# 학과 맛보기: reachable from the title, runs the department's own game as a non-major, then one problem.
Check ($game -match 'OpenTaste\(\)') 'The title has no 학과 맛보기 button.'
Check ($game -match 'if \(tasteOpen && practice == null\) \{ DrawTaste\(\); return; \}') 'Taste screens are not drawn.'
Check ($menus -match 'if \(tasteOpen\) \{ FinishTasteGame\(\); return; \}') 'Closing the taste minigame must lead to its problem, not the practice menu.'
Check ($taste -match 'k != MiniGameKind\.Cards && k != MiniGameKind\.Timing && k != MiniGameKind\.Coffee') 'Taste must prefer the department''s own minigame.'
Check ($taste -match 'MiniGame\.Easy = true;' -and $taste -match 'MiniGames\.Create\(tasteTheme, 0, true, false\)') 'Taste must run in non-major practice mode.'
Check ($taste -notmatch 'affection\s*[-+]?=|EndingBook\.|GameSave\.|fitRun\.') 'Taste must not touch affection, endings, saves or the fit report.'

# Every department has something to taste: a minigame and a multiple-choice problem.
foreach ($file in Get-ChildItem (Join-Path $root 'Assets/Scripts/Stories') -Recurse -Filter '*Story.cs') {
    $text = Get-Content $file.FullName -Raw -Encoding UTF8
    if ($text -notmatch 'College = "') { continue }
    Check ($text -match 'Kind = MiniGameKind\.') "$($file.Name) has no minigame to taste."
    Check ($text -match 'Minor = ') "$($file.Name) has no multiple-choice problem to taste."
}

# 결과지 QR: offline text, size-capped, opened from the fit report and the taste result.
Check ($qr -match 'ResultQrMaxBytes = \d+' -and $qr -match 'ECCLevel\.L') 'Result QR must cap its size.'
Check ($fit -match 'OpenResultQr\(fitReport\.Major') 'Fit report has no 결과지 QR button.'
Check ($taste -match 'OpenResultQr\("학과 맛보기 결과지"') 'Taste result has no 결과지 QR button.'
Check ($game -match 'if \(resultQrOpen\) \{ DrawResultQr\(\); return; \}') 'Result QR screen is not drawn.'
Write-Output 'PASS taste mode and result QR: title entry, own minigame as non-major, one problem, offline result QR.'