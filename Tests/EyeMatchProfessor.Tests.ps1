$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$match=Get-Content (Join-Path $root 'Assets/Scripts/GameController.GazeEyeMatch.cs') -Raw -Encoding UTF8
$highlight=Get-Content (Join-Path $root 'Assets/Scripts/GameController.GazeHighlight.cs') -Raw -Encoding UTF8
if($match -match 'ProfSimEye_\{i|MatchFrameAt\(|심한뫼 교수님') { throw 'Eye match still shows the fixed Sim video or identity.' }
if($match -match 'Professor.Picture\(selected, who, "Happy"\)' -or $match -notmatch 'ProfessorMatchEyes.TryGet') { throw 'Neutral portrait and its own measured eye anchors must be used.' }
if($match -notmatch 'MatchEyeStrip' -or $match -notmatch 'matchEyeFeather') { throw 'Eye-only crop and feathered edge missing.' }
if($highlight -match '특별 출연 · 심한뫼|옆 연구실 심한뫼') { throw 'Story introduction still replaces the chosen professor.' }
if($highlight -notmatch 'DrawMatchProfessorSelection') { throw 'Highlight professor choice missing.' }
if($match -notmatch 'DrawManualMatch\(\)' -or $match -notmatch 'MatchTarget\(float played\)') { throw 'Existing mouse or gaze route removed.' }
'PASS selected eye-match professor integration.'
