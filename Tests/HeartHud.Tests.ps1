$ErrorActionPreference = 'Stop'
Add-Type -Path @("$PSScriptRoot/../Assets/Scripts/HeartRatePacket.cs", "$PSScriptRoot/../Assets/Scripts/HeartRateTracker.cs", "$PSScriptRoot/../Assets/Scripts/HeartHudModel.cs")
function Check([bool]$condition, [string]$message) { if (-not $condition) { throw $message } }
$tracker = New-Object HeartRateTracker
Check ([HeartHudModel]::State($tracker, 0) -eq [HeartHudState]::Hidden) 'No packets must hide HUD.'
$packet = New-Object HeartRatePacket
$packet.Ok = $true
$packet.Bpm = 60
$tracker.Feed($packet, 1)
Check ([HeartHudModel]::State($tracker, 1) -eq [HeartHudState]::Valid -and $tracker.Bpm -eq 60) 'Valid packet must show bpm.'
Check ([HeartHudModel]::State($tracker, 6) -eq [HeartHudState]::Valid) 'Signal remains valid at five seconds.'
Check ([HeartHudModel]::State($tracker, 6.01) -eq [HeartHudState]::Disconnected) 'Signal must time out after five seconds.'
$packet.Ok = $false
$tracker.Feed($packet, 7)
Check ([HeartHudModel]::State($tracker, 7) -eq [HeartHudState]::OffBody) 'Invalid measurement must show wear check.'
Check ([Math]::Abs([HeartHudModel]::AdvancePhase(0.13, 1, 60) - 0.13) -lt 1e-9) '60 bpm pulse must repeat every second.'
Check ([HeartHudModel]::Pulse(0.13, $true) -gt [HeartHudModel]::Pulse(0.39, $true)) 'First beat must exceed second beat.'
Check ([HeartHudModel]::Pulse(0.13, $false) -eq 1) 'Disabled effects must keep heart still.'
Check ([HeartHudModel]::ColorRgb([HeartHudState]::Valid, [HeartLevel]::High) -eq 0xb51f42) 'High heart level color must be red.'
$display = New-Object HeartHudDisplay
$empty = New-Object HeartRateTracker
$invalid = New-Object HeartRatePacket
$invalid.Ok = $false
$empty.Feed($invalid, 0)
$display.Update($empty, 0)
Check ($display.State -eq [HeartHudState]::OffBody) 'No valid sample must show wear check.'
$display = New-Object HeartHudDisplay
$source = New-Object HeartRateTracker
$packet.Ok = $true
$packet.Bpm = 80
$source.Feed($packet, 0)
$display.Update($source, 0)
$packet.Ok = $false
$source.Feed($packet, 10)
$display.Update($source, 10)
Check ($display.State -eq [HeartHudState]::Valid -and [Math]::Abs($display.Bpm - 80) -le 2) 'Off-body at ten seconds must retain nearby displayed bpm.'
$at10 = $display.Bpm
$display.Update($source, 10.1)
Check ([Math]::Abs($display.Bpm - $at10) -lt 0.2) 'Substitute bpm must vary continuously.'
Check ($source.Bpm -eq 80 -and -not $source.Valid(10.1)) 'Substitution must not change the tracker.'
$display.Update($source, 30)
Check ($display.State -eq [HeartHudState]::Valid) 'Substitution includes the 30-second boundary.'
$display.Update($source, 31)
Check ($display.State -eq [HeartHudState]::Disconnected) 'At 31 seconds a disconnected signal must be shown.'
$source.Feed($packet, 31)
$display.Update($source, 31)
Check ($display.State -eq [HeartHudState]::OffBody) 'At 31 seconds an off-body signal must be shown.'
$phase = [HeartHudModel]::AdvancePhase(0.2, 0.1, 60)
$next = [HeartHudModel]::AdvancePhase($phase, 0.1, 120)
Check ([Math]::Abs($phase - 0.3) -lt 1e-9 -and [Math]::Abs($next - 0.5) -lt 1e-9) 'Bpm changes must advance continuously from previous phase.'
Write-Output 'HeartHud tests passed.'
