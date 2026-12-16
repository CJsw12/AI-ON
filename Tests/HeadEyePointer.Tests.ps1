$ErrorActionPreference = 'Stop'
Add-Type -Path "$PSScriptRoot/../Assets/Scripts/HeadEyePointer.cs"
function Check([bool]$ok, [string]$message) { if (!$ok) { throw $message } }
function List { ,(New-Object 'System.Collections.Generic.List[double[]]') }
function Predict($p, $yaw, $pitch, $lx, $ly) {
    $x = 0.0; $y = 0.0
    $p.Predict($yaw, $pitch, $lx, $ly, [ref]$x, [ref]$y)
    return @($x, $y)
}
$targets = @(@(.5, .5), @(.1, .12), @(.9, .12), @(.1, .88), @(.9, .88))

# 1. Head only: x = .5 + 2*yaw, y = .5 - 2.5*pitch, eyes still.
$s = List; $t = List
foreach ($tg in $targets) { foreach ($n in 1..6) {
    $s.Add([double[]]@((($tg[0] - .5) / 2), (($tg[1] - .5) / -2.5), 0, 0)); $t.Add([double[]]$tg) } }
$p = New-Object HeadEyePointer
Check ($p.Fit($s, $t)) 'Head-only samples must fit.'
$r = Predict $p .1 -.08 0 0
Check ([math]::Abs($r[0] - .7) -lt .02 -and [math]::Abs($r[1] - .7) -lt .02) "Head-only prediction off: $r"

# 2. Head moves most of the way, eyes do the rest (eye gain .4 on the leftover).
$s = List; $t = List
$rng = New-Object System.Random 7
foreach ($tg in $targets) { foreach ($n in 1..8) {
    $lx = ($rng.NextDouble() - .5) * .3; $ly = ($rng.NextDouble() - .5) * .3
    $yaw = (($tg[0] - .5) - .4 * $lx) / 2; $pitch = (($tg[1] - .5) - .4 * $ly) / -2.5
    $s.Add([double[]]@($yaw, $pitch, $lx, $ly)); $t.Add([double[]]$tg) } }
$p = New-Object HeadEyePointer
Check ($p.Fit($s, $t)) 'Head+eye samples must fit.'
$r = Predict $p .05 .04 .1 -.1
$ex = .5 + 2 * .05 + .4 * .1; $ey = .5 - 2.5 * .04 + .4 * -.1
Check ([math]::Abs($r[0] - $ex) -lt .03 -and [math]::Abs($r[1] - $ey) -lt .03) "Head+eye prediction off: $r expected $ex,$ey"

# 3. Extreme eye values cannot move the point more than EyeRange.
$lo = Predict $p .05 .04 -1000 -1000
$hi = Predict $p .05 .04 1000 1000
Check ([math]::Abs($hi[0] - $lo[0]) -le 2 * [HeadEyePointer]::EyeRange + 1e-9) 'Eye share on x exceeds EyeRange.'
Check ([math]::Abs($hi[1] - $lo[1]) -le 2 * [HeadEyePointer]::EyeRange + 1e-9) 'Eye share on y exceeds EyeRange.'
Check ([math]::Abs($hi[0] - $lo[0]) -gt .1) 'Eyes must still move the point.'

# 3b. Eyes almost still during calibration: blendshape noise must not get a large gain.
$s = List; $t = List
foreach ($tg in $targets) { foreach ($n in 1..8) {
    $s.Add([double[]]@((($tg[0] - .5) / 2), (($tg[1] - .5) / -2.5), (($rng.NextDouble() - .5) * .002), (($rng.NextDouble() - .5) * .002))); $t.Add([double[]]$tg) } }
$p2 = New-Object HeadEyePointer
Check ($p2.Fit($s, $t)) 'Still-eye samples must fit on the head alone.'
$a = Predict $p2 .1 -.08 -.05 -.05; $b = Predict $p2 .1 -.08 .05 .05
Check ([math]::Abs($a[0] - $b[0]) -lt 1e-9 -and [math]::Abs($a[1] - $b[1]) -lt 1e-9) 'Still eyes must get no eye gain.'
Check ($p2.Describe() -like 'head-eye x=*') 'Describe must report the fitted coefficients.'

# 3c. Body moved between postures: the head position term keeps the point on target.
#     Truth: x = .5 + 2*yaw - 3*headX, y = .5 - 2.5*pitch + 2*headY (metres).
$s = List; $t = List
foreach ($px in @(-.1, 0, .1)) { foreach ($py in @(-.03, 0, .03)) { foreach ($tg in $targets) {
    $yaw = (($tg[0] - .5) + 3 * $px) / 2; $pitch = (($tg[1] - .5) - 2 * $py) / -2.5
    $s.Add([double[]]@($yaw, $pitch, 0, 0, $px, $py)); $t.Add([double[]]$tg) } } }
$p3 = New-Object HeadEyePointer
Check ($p3.Fit($s, $t)) 'Multi-posture samples must fit.'
Check ($p3.UsesPosition) 'Body movement during calibration must enable the position term.'
$x = 0.0; $y = 0.0
$p3.Predict(.1, -.04, 0, 0, .05, .02, [ref]$x, [ref]$y)
Check ([math]::Abs($x - .55) -lt .02 -and [math]::Abs($y - .64) -lt .02) "Position-aware prediction off: $x,$y"
$p3.Predict(.1, -.04, 0, 0, [double]::NaN, [double]::NaN, [ref]$x, [ref]$y)
Check (-not [double]::IsNaN($x) -and -not [double]::IsNaN($y)) 'A missing position must fall back, not NaN.'
Check (-not $p2.UsesPosition) 'A one-posture calibration must not use the position term.'

# 4. Degenerate input: no head movement, too few samples, NaN.
$s = List; $t = List
foreach ($tg in $targets) { $s.Add([double[]]@(0, 0, .1, .1)); $t.Add([double[]]$tg) }
$p = New-Object HeadEyePointer
Check (-not $p.Fit($s, $t)) 'A still head must not fit.'
$r = Predict $p .1 .1 0 0
Check (-not [double]::IsNaN($r[0]) -and -not [double]::IsNaN($r[1])) 'Unfitted prediction must not be NaN.'
$s2 = List; $t2 = List; $s2.Add([double[]]@(.1, .1, 0, 0)); $t2.Add([double[]]@(.5, .5))
Check (-not $p.Fit($s2, $t2)) 'Too few samples must not fit.'
$s3 = List; $t3 = List
foreach ($tg in $targets) { $s3.Add([double[]]@([double]::NaN, .1, 0, 0)); $t3.Add([double[]]$tg) }
Check (-not $p.Fit($s3, $t3)) 'NaN samples must not fit.'

# 5. Save/Load round-trip (with and without position) and malformed input.
$fresh = New-Object HeadEyePointer
Check ($fresh.Save() -eq '') 'Unfitted Save must return empty string.'

$savedPos = $p3.Save(42.5)
Check (-not [string]::IsNullOrEmpty($savedPos)) 'Fitted Save must return non-empty string.'
$loadedPos = New-Object HeadEyePointer
$loadedErr = 0.0
Check ($loadedPos.Load($savedPos, [ref]$loadedErr)) 'Valid Save string with position must load.'
Check ($loadedPos.Ready -and $loadedPos.UsesPosition) 'Loaded multi-posture pointer must restore Ready and UsesPosition.'
Check ([math]::Abs($loadedErr - 42.5) -lt 1e-4) "Loaded checkError mismatch: $loadedErr"
$ox = 0.0; $oy = 0.0; $lx = 0.0; $ly = 0.0
$p3.Predict(.1, -.04, .02, -.01, .05, .02, [ref]$ox, [ref]$oy)
$loadedPos.Predict(.1, -.04, .02, -.01, .05, .02, [ref]$lx, [ref]$ly)
Check ([math]::Abs($ox - $lx) -lt 1e-12 -and [math]::Abs($oy - $ly) -lt 1e-12) "Loaded position prediction mismatch: ($lx,$ly) vs ($ox,$oy)"

$savedNoPos = $p2.Save()
$loadedNoPos = New-Object HeadEyePointer
Check ($loadedNoPos.Load($savedNoPos)) 'Valid Save string without position must load.'
Check ($loadedNoPos.Ready -and -not $loadedNoPos.UsesPosition) 'Loaded single-posture pointer must preserve UsesPosition=false.'
$a2 = Predict $p2 .1 -.08 -.05 -.05
$b2 = Predict $loadedNoPos .1 -.08 -.05 -.05
Check ([math]::Abs($a2[0] - $b2[0]) -lt 1e-12 -and [math]::Abs($a2[1] - $b2[1]) -lt 1e-12) 'Loaded single-posture prediction mismatch.'

foreach ($bad in @('', 'v2|0|0|0|0|0|0|0|0|0|0|0|0|0|0', 'v1|0|10|NaN|0|0|0|0|0|0|0|0|0|0|0', 'v1|0|10|1|2', 'v1|9|10|0|0|0|0|0|0|0|0|0|0|0|0')) {
    Check (-not $loadedPos.Load($bad)) "Malformed input must fail Load: $bad"
}
Check ($loadedPos.Ready -and $loadedPos.UsesPosition) 'Failed Load must leave existing fitted state intact.'
$loadedPos.Predict(.1, -.04, .02, -.01, .05, .02, [ref]$lx, [ref]$ly)
Check ([math]::Abs($ox - $lx) -lt 1e-12 -and [math]::Abs($oy - $ly) -lt 1e-12) 'Failed Load must not alter existing coefficients.'

Write-Output 'PASS head+eye pointer: head-only fit, eye refinement, eye share cap, degenerate input, save/load.'
