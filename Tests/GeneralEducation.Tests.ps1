$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot/../Assets/Scripts/GeneralEducation.cs"
function Check([bool]$ok,[string]$message){if(-not $ok){throw $message}}
for($chapter=1;$chapter -le 6;$chapter++){
 for($stage=0;$stage -le 1;$stage++){
  Check ([GeneralEducation]::ShouldStart($chapter,$stage,$false) -eq ($chapter -eq 4 -and $stage -eq 1)) 'Only the last slot of chapter four enters the stretch class.'
  Check (-not [GeneralEducation]::ShouldStart($chapter,$stage,$true)) 'Completed class must not repeat.'
  Check ([GeneralEducation]::ShouldStartSign($chapter,$stage,$false) -eq ($chapter -eq 2 -and $stage -eq 1)) 'Only the last slot of chapter two enters the sign class.'
  Check (-not [GeneralEducation]::ShouldStartSign($chapter,$stage,$true)) 'Completed sign class must not repeat.'
 }
}
Check (-not [GeneralEducation]::CompletedOnLoad($false,$false)) 'Legacy saves must not fabricate attendance.'
Check (-not [GeneralEducation]::CompletedOnLoad($true,$false)) 'Explicit not-completed record must be respected.'
Check ([GeneralEducation]::CompletedOnLoad($true,$true)) 'Explicit completed record survives loading.'
Write-Output 'PASS general education chapter gate and legacy-save rules.'
