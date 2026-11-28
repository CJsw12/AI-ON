$ErrorActionPreference = 'Stop'
Add-Type -Path "$PSScriptRoot/../Assets/Scripts/HeartLineTrigger.cs"
function Check([bool]$v,[string]$m) { if (-not $v) { throw $m } }
function NewTrigger { $t = New-Object HeartLineTrigger; $t.Start(); return $t }
$t = NewTrigger; $t.EndCountdown([double]::NaN); Check ($t.Feed(4,100,$true,$false) -eq [HeartLineStage]::None) 'Missing baseline'
$t = NewTrigger; $null=$t.Feed(0,80,$true,$false); $null=$t.Feed(1,80,$true,$false); $t.EndCountdown(99)
Check ($t.Feed(3,86,$true,$false) -eq [HeartLineStage]::None) 'First packet'
Check ($t.Feed(4,86,$true,$false) -eq [HeartLineStage]::One) 'Second packet'
Check ($t.Feed(5,92,$true,$false) -eq [HeartLineStage]::None) 'Cooldown'
Check ($t.Feed(6,92,$true,$false) -eq [HeartLineStage]::None) 'Cooldown two'
Check ($t.Feed(8,92,$true,$false) -eq [HeartLineStage]::Two) 'Second stage'
Check ($t.Feed(20,100,$true,$false) -eq [HeartLineStage]::None) 'No repeat'
$t = NewTrigger; $t.EndCountdown(80); $null=$t.Feed(1,86,$true,$false); $null=$t.Feed(2,0,$false,$false); Check ($t.Feed(3,86,$true,$false) -eq [HeartLineStage]::One) 'Invalid ignored'
$t = NewTrigger; $t.EndCountdown(80); $null=$t.Feed(1,80,$true,$false); $null=$t.Feed(2,85,$true,$false); Check ($t.Feed(3,85,$true,$false) -eq [HeartLineStage]::One) 'Rapid rise'
$t = NewTrigger; $t.EndCountdown(80); $null=$t.Feed(1,83,$true,$true); Check ($t.Feed(2,83,$true,$true) -eq [HeartLineStage]::One) 'Opportunity'
foreach ($game in @($false,$true)) { $pool=New-Object HeartLineDialogue; $seen=@{}; for($i=0;$i -lt 20;$i++) { $line=$pool.Next([HeartLineStage]::One,$game,($i % 2 -eq 0)); if ($line) { Check (-not $seen.ContainsKey($line)) 'Duplicate line'; $seen[$line]=$true } } }
$t = NewTrigger; $null=$t.Feed(0,0,$false,$false); $t.EndCountdown(80); $null=$t.Feed(1,92,$true,$false); Check ($t.Feed(2,92,$true,$false) -eq [HeartLineStage]::Two) 'Two may trigger first'
Check ($t.Feed(6,86,$true,$false) -eq [HeartLineStage]::One) 'One may follow two'
for ($i=8; $i -lt 20; $i++) { Check ($t.Feed($i,100,$true,$true) -eq [HeartLineStage]::None) 'Maximum and stage uniqueness' }
$t.Stop(); Check ($t.Feed(30,100,$true,$true) -eq [HeartLineStage]::None) 'Stopped game'
Write-Output 'HeartLineTrigger tests passed.'
