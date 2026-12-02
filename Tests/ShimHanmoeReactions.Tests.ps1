$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
Add-Type -Path "$repo/Assets/Scripts/ShimHanmoeReactions.cs"
function Check([bool]$ok,[string]$message){if(!$ok){throw $message}}
$boundaries=@(@(-100,0),@(-1,0),@(0,1),@(2,1),@(3,2),@(5,2),@(6,3),@(9,3),@(10,4),@(100,4))
foreach($pair in $boundaries){Check ([ShimHanmoeReactions]::Tier($pair[0]) -eq $pair[1]) 'Affection tier boundary changed.'}
$doc=[IO.File]::ReadAllText("$repo/docs/plans/ShimHanmoe-Reaction-Lines.md")
$rows=[regex]::Matches($doc,'(?m)^\| [^|]+ \| ([^|]+) \| ([a-f0-9]{12})\.ogg \|')
Check ($rows.Count -eq 45) 'Expected all 45 documented reactions.'
$seen=@{}
$voiceIndex=@{}
foreach($row in [IO.File]::ReadAllLines("$repo/Assets/Resources/Voice/ShimHanmoe/lines.txt")){
 $parts=$row -split "`t",2
 if($parts.Count -eq 2){$voiceIndex[$parts[1]]=$parts[0]}
}
for($tier=0;$tier -lt 5;$tier++){
 $affection=@(-1,0,3,6,10)[$tier]
 for($variant=0;$variant -lt 3;$variant++){
  for($category=0;$category -lt 3;$category++){
   $delta=@(2,0,-1)[$category];$index=$tier*9+$variant*3+$category
   $entry=[ShimHanmoeReactions]::Select($affection,$delta,$variant)
   Check ($entry.Text -ceq $rows[$index].Groups[1].Value.Trim()) 'Subtitle differs from the recorded script.'
   Check ($entry.File -eq $rows[$index].Groups[2].Value) 'Wrong audio file selected.'
   Check ([ShimHanmoeReactions]::FromKey($entry.Key) -eq $entry) 'Saved result key must recover the same reaction.'
   Check (Test-Path "$repo/Assets/Resources/Voice/ShimHanmoe/$($entry.File).ogg") 'Missing reaction audio.'
   Check (Test-Path "$repo/Assets/Resources/Voice/ShimHanmoe/$($entry.File).ogg.meta") 'Missing audio meta.'
   Check ($voiceIndex[$entry.Text] -eq $entry.File) 'Recorded text must remain registered in the voice index.'
   $seen[$entry.Key]=$true
  }
 }
}
Check ($seen.Count -eq 45) 'Every recorded reaction must be reachable.'
Check ($null -eq [ShimHanmoeReactions]::FromKey('shim-reaction/../../bad')) 'Unknown keys must not resolve arbitrary resources.'
Check ([ShimHanmoeReactions]::Select(0,1,0) -eq [ShimHanmoeReactions]::Select(0,2,0)) 'All positive deltas use praise.'
Check ([ShimHanmoeReactions]::Select(0,-2,0) -eq [ShimHanmoeReactions]::Select(0,-1,0)) 'All negative deltas use disappointment.'
Write-Output 'PASS 45 reachable reactions, tier boundaries, score signs, exact recorded text, save keys and audio assets.'
