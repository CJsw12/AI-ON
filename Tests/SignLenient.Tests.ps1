$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$paths = @('SignFeatures.cs','SignVote.cs','SignLabels.cs','KnnClassifier.cs','SignGameSession.cs','SignRuleClassifier.cs') | ForEach-Object { Join-Path $repo "Assets/Scripts/Sign/$_" }
Add-Type -Path $paths
function Assert($condition, $message) { if (-not $condition) { throw $message } }
function Features([double[]]$degrees, [double]$direction) {
    $f=New-Object float[] 57
    for($i=0;$i -lt 5;$i++){ for($j=0;$j -lt 3;$j++){ $f[42+3*$i+$j]=[float]($degrees[$i]*[Math]::PI/540) } }
    $f[18]=[float][Math]::Cos($direction*[Math]::PI/180); $f[19]=[float](-[Math]::Sin($direction*[Math]::PI/180))
    return ,$f
}
$r=[string][char]0x3139; $si=[string][char]0x3145; $b=[string][char]0x3142
$f=Features @(400,460,480,480,480) 90
Assert ([SignRuleClassifier]::Classify($f) -cne $b) 'extended strict'
Assert ([SignRuleClassifier]::MatchesTarget($f,$b,$true)) 'extended lenient'
Assert (-not [SignRuleClassifier]::MatchesTarget($f,$r,$true)) 'wrong target'
$f=Features @(400,480,480,430,400) -90
Assert ($null -eq [SignRuleClassifier]::Classify($f)) 'bent strict'
Assert ([SignRuleClassifier]::MatchesTarget($f,$si,$true)) 'bent lenient'
$f=Features @(400,480,480,480,400) 0
$f[10]=0; $f[11]=0; $f[16]=1; $f[17]=0; $f[18]=1; $f[19]=0; $f[24]=[float](1+[Math]::Cos(22*[Math]::PI/180)); $f[25]=[float][Math]::Sin(22*[Math]::PI/180)
Assert ($null -eq [SignRuleClassifier]::Classify($f)) '22 degrees strict'
Assert ([SignRuleClassifier]::MatchesTarget($f,$r,$true)) '22 degrees lenient'
$f=Features @(400,480,480,400,400) -90
$f[10]=0; $f[11]=0; $f[16]=1; $f[17]=0; $f[8]=[float][Math]::Cos(75*[Math]::PI/180); $f[9]=[float][Math]::Sin(75*[Math]::PI/180)
Assert ($null -eq [SignRuleClassifier]::Classify($f)) '75 degrees strict'
Assert ([SignRuleClassifier]::MatchesTarget($f,$si,$true)) '75 degrees lenient'
$labels=[SignLabels]::new([string[]]@('A','B'))
$samples=[System.Collections.Generic.List[KnnClassifier+Sample]]::new()
for($i=0;$i -lt 5;$i++){ $label=if($i -lt 2){0}else{1}; $samples.Add([KnnClassifier+Sample]::new([float[]]@($i),$label)) }
$knn=[KnnClassifier]::new($samples,$labels,5,0,1); $score=$knn.Classify([float[]]@(10))
Assert ($score.Rejected -and $score.LabelVotes[0] -eq 2) 'two target votes despite distance'
Assert ($score.LabelVotes[0] -ge [SignVote]::LenientTargetVotes) 'two accepted'
$samples[1]=[KnnClassifier+Sample]::new([float[]]@(1),1)
$knn=[KnnClassifier]::new($samples,$labels,5,0,1); $score=$knn.Classify([float[]]@(10))
Assert ($score.LabelVotes[0] -eq 1 -and $score.LabelVotes[0] -lt [SignVote]::LenientTargetVotes) 'one rejected'
$v=[SignVote]::new(); $v.SetTarget(0,$true)
foreach($t in 0,100,200,300,400){ $result=$v.Add($t,0) }
Assert ($result.Confirmed) 'lenient 0.4 seconds'
$v=[SignVote]::new(); foreach($t in 0,100,200,300,400){ $result=$v.Add($t,0) }; Assert (-not $result.Confirmed) 'strict 0.6 seconds'
$v=[SignVote]::new(); $v.SetTarget(0,$true); foreach($pair in @(@(0,1),@(10,1),@(20,1),@(30,0),@(40,0))){$result=$v.Add($pair[0],$pair[1])}; Assert ($result.Label -eq 0) 'target 40 percent'
foreach($progress in @(0.5,0.4)) {
 $g=[SignGameSession]::new($labels); $g.SetLenient($true); $g.BeginPractice(); $g.Update(0,$null); $g.SkipPracticeLetter(); $g.SkipPracticeLetter()
 Assert ($g.RemainingMs(0) -eq 12000) 'lenient timeout'; $g.ObserveTargetProgress($progress); $g.Update(12000,$null)
 Assert ($g.Answers[0].Correct -eq ($progress -ge 0.5)) 'near miss result'; Assert ($g.Answers[0].NearMiss -eq ($progress -ge 0.5)) 'near miss mark'
}
$g=[SignGameSession]::new($labels); $g.BeginPractice(); $g.Update(0,$null); $g.SkipPracticeLetter(); $g.SkipPracticeLetter(); $g.ObserveTargetProgress(0.9); $g.Update(8000,$null); Assert (-not $g.Answers[0].Correct) 'strict timeout'
Write-Output 'Sign leniency tests passed'




