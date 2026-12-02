$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/../Assets/Scripts/GeneralEducation.cs"
function Check([bool]$ok,[string]$message){if(-not $ok){throw $message}}
for($chapter=1;$chapter -le 6;$chapter++){
 for($stage=0;$stage -le 1;$stage++){
  Check ([GeneralEducation]::ShouldStart($chapter,$stage,$false) -eq ($chapter -eq 3 -and $stage -eq 1)) 'Only the last slot of chapter three enters the class.'
  Check (-not [GeneralEducation]::ShouldStart($chapter,$stage,$true)) 'Completed class must not repeat.'
 }
}
Check (-not [GeneralEducation]::CompletedOnLoad($false,$false)) 'Legacy saves must not fabricate attendance.'
Check (-not [GeneralEducation]::CompletedOnLoad($true,$false)) 'Explicit not-completed record must be respected.'
Check ([GeneralEducation]::CompletedOnLoad($true,$true)) 'Explicit completed record survives loading.'
Write-Output 'PASS general education chapter gate and legacy-save rules.'
