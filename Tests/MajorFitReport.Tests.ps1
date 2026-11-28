$ErrorActionPreference = 'Stop'
Add-Type -Path @("$PSScriptRoot/../Assets/Scripts/MajorFitData.cs", "$PSScriptRoot/../Assets/Scripts/MajorFitReport.cs")
function Check([bool]$condition, [string]$message) { if (-not $condition) { throw $message } }
Check ([MajorFitReport]::LevelFor(0,0.975) -eq 0 -and [MajorFitReport]::LevelFor(1,0.85) -eq 1 -and [MajorFitReport]::LevelFor(5,0.975) -eq 1 -and [MajorFitReport]::LevelFor(5,1.0) -eq 2) 'Score boundaries 39, 40, 69, 70.'
Check ([MajorFitReport]::LevelFor(10,0) -eq 1 -and [MajorFitReport]::LevelFor(-3,0) -eq 0 -and [MajorFitReport]::LevelFor(20,1) -eq 2) 'Affection clamp and high affection with no game success.'
Check ([MajorFitReport]::LevelFor(0,0.9875) -eq 1) 'Midpoint rounds up to 40.'
Check ([MajorFitReport]::StyleFor(3,3,3,3) -eq 0 -and [MajorFitReport]::StyleFor(0,2,2,1) -eq 1) 'Style tie order.'
$run = New-Object FitRun
$q = New-Object FitQuizRecord; $q.Result = 2; $run.Quizzes.Add($q)
$g = New-Object FitGameRecord; $g.Dedicated = $true; $g.Delta = 2; $run.Games.Add($g); $run.InterestChoices=99
$available=$false
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 1 -and $available) 'Dedicated game score.'
$shared = New-Object FitGameRecord; $shared.Delta=0; $run.Games.Add($shared)
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 1) 'Dedicated games take priority over shared games.'
$dedicated2 = New-Object FitGameRecord; $dedicated2.Dedicated=$true; $dedicated2.Delta=0; $run.Games.Add($dedicated2)
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 0.5) 'Multiple dedicated games are averaged.'
$run.Games.Remove($dedicated2) | Out-Null
$g.Skipped=$true
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 0.5 -and -not $available) 'Skipped dedicated games are excluded, leaving neutral when none remain.'
$g.Dedicated=$false; $g.Skipped=$false
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 0.5 -and $available) 'Shared games are averaged when no dedicated game exists.'
$shared.Skipped=$true
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 1) 'Skipped shared game excluded.'
$g.Skipped=$true
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 0.5 -and -not $available) 'Only skipped games use neutral score.'
$run = New-Object FitRun
Check ([MajorFitReport]::GameScore($run,[ref]$available) -eq 0.5 -and -not $available) 'Missing game records use neutral score.'
$emptyReport = [MajorFitReport]::Build($run,[MajorFitData]::All[0],0,0,0,0,0,$null,0)
Check ($emptyReport.Reasons.Length -eq 2) 'Missing game records omit game reason.'
$game = New-Object FitGameRecord; $game.Delta=2; $run.Games.Add($game)
$withGame = [MajorFitReport]::Build($run,[MajorFitData]::All[0],0,0,0,0,0,$null,0)
Check ($withGame.Reasons.Length -eq 3 -and $withGame.Reasons[1] -eq '전공 미니게임을 멋지게 해냈어요') 'Game reason and order.'
$game.Delta=1; $withGame = [MajorFitReport]::Build($run,[MajorFitData]::All[0],10,0,0,0,0,$null,0)
Check ($withGame.Reasons[1] -eq '전공 미니게임을 무난하게 마쳤어요') 'Middle game reason.'
$game.Delta=0; $withGame = [MajorFitReport]::Build($run,[MajorFitData]::All[0],10,0,0,0,0,$null,0)
Check ($withGame.LevelIndex -eq 1 -and $withGame.Reasons[1] -eq '전공 미니게임은 아직 연습이 더 필요해요') 'Low game reason and mixed result.'
$run = New-Object FitRun
Check ([MajorFitData]::All.Length -eq 16) 'All sixteen majors.'
foreach ($d in [MajorFitData]::All) { Check ($d.FirstYearCourses.Length -eq 3 -and $d.Traits.Length -eq 5) 'Course and trait dimensions.'; foreach($v in $d.Traits) { Check ($v -ge 0 -and $v -le 2) 'Trait range.' } }
Check ([MajorFitData]::Find('컴퓨터공학과').FirstYearCourses[0] -eq 'C프로그래밍') 'Researched computer science course.'
Check ([MajorFitData]::Find('물리학과').Traits[4] -eq 0 -and [MajorFitData]::Find('체육학과').FirstYearCourses[1] -eq '수영') 'Researched traits and courses.'
foreach ($kind in @('Cards','Timing','Coffee','BugHunt','CircuitProbe','PriceTag','Rhythm','Route','Cashier','Tray','Molecule','Indicator','Microscope','BasePair','Stroop','Observation','Chord','Mixer','ImpactLab','Lecture')) { Check (([MajorFitData]::GameTraits($kind) | Measure-Object -Sum).Sum -gt 0) "Missing game trait mapping: $kind" }
$report = [MajorFitReport]::Build($run,[MajorFitData]::All[0],0,0,0,0,0,$null,0)
Check ($report.Study.Length -eq 1 -and $report.Study[0].Contains([MajorFitData]::All[0].FirstYearCourses[0])) 'Course fallback.'
Check ($report.Recommendations.Length -eq 2 -and $report.Recommendations[0] -ne $report.Major -and $report.Recommendations[1] -ne $report.Major -and $report.Recommendations[0] -ne $report.Recommendations[1]) 'Recommendations distinct and exclude current.'
$played = New-Object 'bool[]' 16; $played[1] = $true
$report = [MajorFitReport]::Build($run,[MajorFitData]::All[0],0,0,0,0,0,$played,0)
Check ($report.Recommendations[0] -ne [MajorFitData]::All[1].Name -and $report.Recommendations[1] -ne [MajorFitData]::All[1].Name) 'Unplayed majors take priority.'
for ($l=0; $l -lt 3; $l++) { for ($s=0; $s -lt 4; $s++) { for ($p=0; $p -lt 2; $p++) { Check ([MajorFitReport]::Comments($l,$s,$p).Length -ge 2) 'Phrase pool.' } } }
Check ([MajorFitReport]::Comments(2,0,0)[0] -eq '질문을 망설이지 않는 학생은 {학과}에서 가장 빨리 성장합니다.') 'Reviewed phrase table indexing.'
Check ([MajorFitReport]::PickComment(2,0,0,'컴퓨터공학과','1') -eq '질문을 망설이지 않는 학생은 컴퓨터공학과에서 가장 빨리 성장합니다.') 'Major placeholder replacement.'
$copy = [MajorFitReport]::Comments(0,0,0); $original = $copy[0]; $copy[0] = 'changed'
Check ([MajorFitReport]::Comments(0,0,0)[0] -eq $original) 'Phrase table must not be mutable through returned array.'
Add-Type -AssemblyName System.Web.Extensions
$json = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$saved = New-Object MajorFitReport; $saved.Faculty=12; $saved.Professor=1; $saved.Major='사회복지학과'
$restored = $json.Deserialize($json.Serialize($saved), [MajorFitReport])
Check ($restored.Faculty -eq 12 -and $restored.Professor -eq 1 -and $restored.Major -eq $saved.Major) 'Report faculty and professor JSON round trip.'
$legacy = $json.Deserialize('{"Major":"legacy"}', [MajorFitReport])
Check ($legacy.Faculty -eq 0 -and $legacy.Professor -eq 0) 'Missing identity fields default to professor zero.'
for ($level=0; $level -lt 3; $level++) { for ($style=0; $style -lt 4; $style++) { for ($who=0; $who -lt 2; $who++) {
    $sample = [MajorFitReport]::Build((New-Object FitRun),[MajorFitData]::All[0],0,0,0,0,0,$null,$who)
    $sample.LevelIndex=$level; $sample.StyleIndex=$style; $sample.Style=@('질문형','팀플형','탐구형','독학형')[$style]; $sample.Professor=$who
    $sample.Comment=[MajorFitReport]::PickComment($level,$style,$who,$sample.Major,'1'); $commentStart=0
    $lines=[MajorFitReport]::ConsultationLines($sample,[ref]$commentStart)
    Check ($lines.Length -gt 5 -and $commentStart -gt 0 -and $commentStart -lt $lines.Length) 'Consultation lines and comment marker.'
    foreach ($line in $lines) { Check (-not [string]::IsNullOrWhiteSpace($line)) 'Consultation line nonempty.' }
    $beforeComment = ($lines | Select-Object -First $commentStart) -join ' '
    Check (-not $beforeComment.Contains('교수님')) 'Consultation uses professor perspective.'
    if($who -eq 0) { Check (-not ($beforeComment -match '요[.!?]')) 'Strict generated lines avoid yo endings.' }
    else { Check (-not $beforeComment.Contains('습니다')) 'Cheerful generated lines avoid formal endings.' }
    Check ($beforeComment.Contains([MajorFitData]::All[0].FirstYearCourses[0])) 'Course fallback included in consultation.'
    if($level -eq 2 -and $who -eq 0) { Check ($beforeComment.Contains('비슷한 결로는')) 'Similar recommendation wording.' }
    elseif($level -ne 2) { Check ($beforeComment.Contains('나 ' + $sample.Recommendations[1])) 'Exploration recommendation wording.' }
} } }
foreach($major in [MajorFitData]::All) {
    $r=[MajorFitReport]::Build((New-Object FitRun),$major,0,0,0,0,0,$null,0); $r.Professor=0; $start=0
    $text=([MajorFitReport]::ConsultationLines($r,[ref]$start) | Select-Object -First $start) -join ' '
    Check (-not ($text -match '요\.')) 'All strict prep endings are converted.'
}
$quizRun=New-Object FitRun; $miss=New-Object FitQuizRecord; $miss.Prompt=('가' * 30) + '?'; $miss.Answer='정답'; $miss.Reason='원래 반응이에요.'; $quizRun.Quizzes.Add($miss)
$sample=[MajorFitReport]::Build($quizRun,[MajorFitData]::All[0],0,0,0,0,0,$null,0); $sample.Professor=0; $commentStart=0
$lines=[MajorFitReport]::ConsultationLines($sample,[ref]$commentStart)
Check (($lines -join ' ').Contains("'$(('가' * 23))…' 문제, 정답은 정답이었습니다.")) 'Long quiz title truncated and question mark removed.'
Check ($lines -contains $miss.Reason) 'Quiz reason preserved verbatim.'
Check (($lines -join ' ').Contains('전공 문제는 1개 중 0개를 맞혔습니다.') -and -not (($lines -join ' ').Contains('미니게임은'))) 'Quiz-only evidence.'
$persisted=$json.Deserialize($json.Serialize($sample),[MajorFitReport]); $persisted.Professor=0
$roundtrip=[MajorFitReport]::ConsultationLines($persisted,[ref]$commentStart)
Check (($roundtrip -contains $miss.Reason) -and $persisted.QuizTotal -eq 1 -and $persisted.StudyDetails[0].Answer -eq '정답') 'Structured facts and study details survive JSON round trip.'
$gameRun=New-Object FitRun; $failed=New-Object FitGameRecord; $failed.Title='실습'; $failed.Delta=0; $failed.Reason='원인입니다.'; $failed.Correction='해결합니다.'; $gameRun.Games.Add($failed)
$sample=[MajorFitReport]::Build($gameRun,[MajorFitData]::All[0],0,0,0,0,0,$null,0); $sample.Professor=0; $commentStart=0
$lines=[MajorFitReport]::ConsultationLines($sample,[ref]$commentStart)
Check (($lines -contains "'실습'에서는 원인입니다.") -and ($lines -contains '해결합니다.')) 'Game reason and correction kept separately.'
Check (-not (($lines -join ' ').Contains('전공 문제는 0개'))) 'No quiz records omit quiz evidence.'
Check (($lines -join ' ').Contains('미니게임은 연습이 조금 더 필요해 보였고.')) 'Game-only evidence.'
$failed.Delta=1; $sample=[MajorFitReport]::Build($gameRun,[MajorFitData]::All[0],0,0,0,0,0,$null,1); $sample.Professor=1
$lines=[MajorFitReport]::ConsultationLines($sample,[ref]$commentStart)
Check (($lines -join ' ').Contains('미니게임도 무난했고!')) 'Middle game evidence.'
$failed.Delta=2; $sample=[MajorFitReport]::Build($gameRun,[MajorFitData]::All[0],0,0,0,0,0,$null,0); $sample.Professor=0
$lines=[MajorFitReport]::ConsultationLines($sample,[ref]$commentStart)
Check (($lines -join ' ').Contains('미니게임은 아주 훌륭했고.')) 'High game evidence.'
$legacyReport=$json.Deserialize($json.Serialize($sample),[MajorFitReport]); $legacyReport.FactVersion=0; $legacyReport.StudyDetails=$null
$lines=[MajorFitReport]::ConsultationLines($legacyReport,[ref]$commentStart)
Check (($lines -join ' ').Contains('미니게임은 아주 훌륭했고.')) 'Legacy summary facts reconstructed.'
$long = ('길' * 75); $sample.Comment=$long; $lines=[MajorFitReport]::ConsultationLines($sample,[ref]$commentStart)
Check ($lines[$commentStart] -eq $long) 'Single long sentence is never split.'
$sample.Comment=('가' * 45) + '. ' + ('나' * 45) + '!'; $lines=[MajorFitReport]::ConsultationLines($sample,[ref]$commentStart)
Check ($lines[$commentStart] -eq (('가' * 45) + '.') -and $lines[$commentStart+1] -eq (('나' * 45) + '!')) 'Long text splits at sentence boundary.'
Check ([MajorFitReport]::ParseNumber('2',2) -eq 1 -and [MajorFitReport]::ParseNumber('3',2) -eq -1 -and [MajorFitReport]::ParseNumber('1 1',2) -eq -1) 'Number validation.'
Check ([MajorFitReport]::PickComment(0,0,0,'test','bad') -eq [MajorFitReport]::PickComment(0,0,0,'test',$null)) 'Invalid AI reply falls back deterministically.'
Write-Output 'MajorFitReport tests passed.'
