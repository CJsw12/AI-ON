$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$match=Get-Content (Join-Path $root 'Assets/Scripts/GameController.GazeEyeMatch.cs') -Raw -Encoding UTF8
$highlight=Get-Content (Join-Path $root 'Assets/Scripts/GameController.GazeHighlight.cs') -Raw -Encoding UTF8
# 2026-12-02: the recorded eye video returns, but only when 심한뫼 (voice ShimHanmoe) is the selected professor.
if($match -notmatch 'matchUseVideo = selected\.Voice == "ShimHanmoe"') { throw 'The eye video must be limited to the selected 심한뫼 professor.' }
if($match -notmatch 'if \(!matchUseVideo\) \{ DrawMatchPortrait\(\); return; \}') { throw 'Other professors must keep their own portrait.' }
if($match -match '"눈빛 맞추기 · 심한뫼') { throw 'The title must name the selected professor.' }
if($match -notmatch 'MatchAssistRadius') { throw 'Near-the-circle matching assist missing.' }
if($match -match 'Professor.Picture\(selected, who, "Happy"\)' -or $match -notmatch 'ProfessorMatchEyes.TryGet') { throw 'Neutral portrait and its own measured eye anchors must be used.' }
if($match -notmatch 'MatchEyeStrip' -or $match -notmatch 'matchEyeFeather') { throw 'Eye-only crop and feathered edge missing.' }
if($highlight -match '특별 출연 · 심한뫼|옆 연구실 심한뫼') { throw 'Story introduction still replaces the chosen professor.' }
if($highlight -notmatch 'DrawMatchProfessorSelection') { throw 'Highlight professor choice missing.' }
if($match -notmatch 'DrawManualMatch\(\)' -or $match -notmatch 'MatchTarget\(float played\)') { throw 'Existing mouse or gaze route removed.' }
'PASS selected eye-match professor integration.'
