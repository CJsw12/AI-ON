$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/../Assets/Scripts/WebcamCalibrationCapture.cs"
function Check([bool]$ok,[string]$message){if(!$ok){throw $message}}
Check (-not [WebcamCalibrationCapture]::ShouldComplete(.9,20)) 'Do not shorten normal fixation.'
Check ([WebcamCalibrationCapture]::ShouldComplete(1.01,5)) 'Finish when normal duration and minimum samples are reached.'
Check (-not [WebcamCalibrationCapture]::ShouldComplete(1.01,2)) 'Slow inference must retain the same capture window.'
Check (-not [WebcamCalibrationCapture]::ShouldComplete(3.9,4)) 'Do not discard four usable samples and restart.'
Check ([WebcamCalibrationCapture]::ShouldComplete(2.1,5)) 'Slow inference completes after enough valid observations.'
Check ([WebcamCalibrationCapture]::ShouldComplete(4.01,0)) 'Lost tracking must time out for an explicit retry.'
Write-Output 'PASS webcam capture: normal duration, slow inference extension, minimum samples, bounded timeout.'
