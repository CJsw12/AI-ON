$ErrorActionPreference = 'Stop'
$rulesPath = Join-Path $PSScriptRoot '..\Assets\Scripts\PhysicsImpactRules.cs'
if (-not (Test-Path -LiteralPath $rulesPath)) {
    throw 'PhysicsImpactRules is not defined yet.'
}
Add-Type -Path $rulesPath

function Assert-True([bool]$condition, [string]$message) {
    if (-not $condition) { throw $message }
}

function Assert-Near([double]$actual, [double]$expected, [string]$message) {
    if ([math]::Abs($actual - $expected) -gt 0.001) {
        throw "$message (expected $expected, got $actual)"
    }
}

$force = [single]0
Assert-True ([PhysicsImpactRules]::TryEvaluate(2, 4, 1, 1.2, 16, [ref]$force)) 'Known one-meter cushion should be safe.'
Assert-Near $force 16 'Average force for 2 kg at 4 m/s over 1 m is 16 N.'

$shortForce = [single]0
$longForce = [single]0
Assert-True ([PhysicsImpactRules]::TryEvaluate(2, 4, 0.5, 1.2, 40, [ref]$shortForce)) 'Short cushion should fit and pass its generous force limit.'
Assert-True ([PhysicsImpactRules]::TryEvaluate(2, 4, 1, 1.2, 40, [ref]$longForce)) 'Longer cushion should fit and pass.'
Assert-True ($longForce -lt $shortForce) 'A longer stopping distance should reduce average force.'

$boundaryForce = [single]0
Assert-True ([PhysicsImpactRules]::TryEvaluate(2, 4, 1, 1, 16, [ref]$boundaryForce)) 'Exact force and distance boundaries should pass.'
Assert-True (-not [PhysicsImpactRules]::TryEvaluate(2, 4, 0.99, 1.2, 16, [ref]$force)) 'Force just above the limit should fail.'
Assert-True (-not [PhysicsImpactRules]::TryEvaluate(2, 4, 1.01, 1, 100, [ref]$force)) 'Pad extending past the stopping boundary should fail.'

Assert-True (-not [PhysicsImpactRules]::TryEvaluate(0, 4, 1, 1.2, 16, [ref]$force)) 'Zero mass should be rejected.'
Assert-True (-not [PhysicsImpactRules]::TryEvaluate(2, [float]::NaN, 1, 1.2, 16, [ref]$force)) 'NaN speed should be rejected.'
Assert-True (-not [PhysicsImpactRules]::TryEvaluate(2, 4, [float]::PositiveInfinity, 1.2, 16, [ref]$force)) 'Infinite cushion should be rejected.'
Assert-True (-not [PhysicsImpactRules]::TryEvaluate(2, 4, 1, 1.2, -1, [ref]$force)) 'Negative force limit should be rejected.'

# Mode 1: Real-time lens braking (StepBrake) — verify all configured rounds are winnable and conserve J = dp
$brakeRounds = @(
    @{ Name = 'Tutorial'; Mass = 4.0; Speed = 2.3; Stop = 6.0; Safe = 5.1; Grace = 0.22 },
    @{ Name = 'Beg1'; Mass = 4.0; Speed = 2.65; Stop = 6.0; Safe = 5.8; Grace = 0.22 },
    @{ Name = 'Beg2'; Mass = 6.0; Speed = 2.5; Stop = 5.9; Safe = 7.5; Grace = 0.22 },
    @{ Name = 'Beg3'; Mass = 5.0; Speed = 2.85; Stop = 6.2; Safe = 7.9; Grace = 0.22 },
    @{ Name = 'Exp1'; Mass = 5.0; Speed = 2.8; Stop = 6.0; Safe = 7.0; Grace = 0.15 },
    @{ Name = 'Exp2'; Mass = 7.0; Speed = 2.6; Stop = 6.0; Safe = 8.5; Grace = 0.15 },
    @{ Name = 'Exp3'; Mass = 6.0; Speed = 3.05; Stop = 6.4; Safe = 9.2; Grace = 0.15 }
)
foreach ($r in $brakeRounds) {
    $pos = [single]0; $vel = [single]$r.Speed; $curF = [single]0; $peak = [single]0; $imp = [single]0; $ov = [single]0
    $out = [PhysicsBrakeOutcome]::Running
    $rampUp = [single]($r.Safe * 0.88); $rampDown = [single]($r.Safe * 1.45)
    for ($step = 0; $step -lt 450 -and $out -eq [PhysicsBrakeOutcome]::Running; $step++) {
        $braking = ($curF -lt ($r.Safe * 0.78))
        $out = [PhysicsImpactRules]::StepBrake($r.Mass, $r.Stop, $r.Safe, $rampUp, $rampDown, $braking, 0.02, $r.Grace, [ref]$pos, [ref]$vel, [ref]$curF, [ref]$peak, [ref]$imp, [ref]$ov)
    }
    Assert-True ($out -eq [PhysicsBrakeOutcome]::SafeStop) "Brake round $($r.Name) should be winnable (got $out, pos=$pos, peak=$peak)"
    Assert-True ($peak -le $r.Safe) "Brake round $($r.Name) peak force must stay within SafeForce"
    Assert-Near $imp ($r.Mass * $r.Speed) "Brake round $($r.Name) impulse J should match momentum change m*v0"
}

# Brief momentary overload inside grace window should survive and recover when released
$pos = [single]0; $vel = [single]2.65; $curF = [single]5.7; $peak = [single]5.7; $imp = [single]0; $ov = [single]0
$out = [PhysicsImpactRules]::StepBrake(4.0, 6.0, 5.8, (5.8 * 0.88), (5.8 * 1.45), $true, 0.05, 0.22, [ref]$pos, [ref]$vel, [ref]$curF, [ref]$peak, [ref]$imp, [ref]$ov)
Assert-True ($out -eq [PhysicsBrakeOutcome]::Running -and $curF -gt 5.8 -and $ov -gt 0) 'Momentary spike inside grace window should warn without instant failure.'
$out = [PhysicsImpactRules]::StepBrake(4.0, 6.0, 5.8, (5.8 * 0.88), (5.8 * 1.45), $false, 0.05, 0.22, [ref]$pos, [ref]$vel, [ref]$curF, [ref]$peak, [ref]$imp, [ref]$ov)
Assert-True ($out -eq [PhysicsBrakeOutcome]::Running -and $curF -lt 5.8) 'Releasing brake immediately drops force below SafeForce.'

# Holding brake continuously must exceed grace window and trigger OverForce
$pos = [single]0; $vel = [single]2.65; $curF = [single]0; $peak = [single]0; $imp = [single]0; $ov = [single]0
$out = [PhysicsBrakeOutcome]::Running
for ($step = 0; $step -lt 150 -and $out -eq [PhysicsBrakeOutcome]::Running; $step++) {
    $out = [PhysicsImpactRules]::StepBrake(4.0, 6.0, 5.8, (5.8 * 0.88), (5.8 * 1.45), $true, 0.02, 0.22, [ref]$pos, [ref]$vel, [ref]$curF, [ref]$peak, [ref]$imp, [ref]$ov)
}
Assert-True ($out -eq [PhysicsBrakeOutcome]::OverForce) 'Continuous braking must trigger OverForce.'

# Never braking must overshoot StopDistance
$pos = [single]0; $vel = [single]2.65; $curF = [single]0; $peak = [single]0; $imp = [single]0; $ov = [single]0
$out = [PhysicsBrakeOutcome]::Running
for ($step = 0; $step -lt 250 -and $out -eq [PhysicsBrakeOutcome]::Running; $step++) {
    $out = [PhysicsImpactRules]::StepBrake(4.0, 6.0, 5.8, (5.8 * 0.88), (5.8 * 1.45), $false, 0.02, 0.22, [ref]$pos, [ref]$vel, [ref]$curF, [ref]$peak, [ref]$imp, [ref]$ov)
}
Assert-True ($out -eq [PhysicsBrakeOutcome]::OverDistance) 'No braking must trigger OverDistance.'

# Invalid StepBrake input
$invOut = [PhysicsImpactRules]::StepBrake(0, 6.0, 5.8, 5.0, 5.0, $true, 0.02, 0.22, [ref]$pos, [ref]$vel, [ref]$curF, [ref]$peak, [ref]$imp, [ref]$ov)
Assert-True ($invOut -eq [PhysicsBrakeOutcome]::Invalid) 'Zero mass in StepBrake must return Invalid.'

# Mode 2: Festival energy-work launch (EvaluateEnergyLaunch & TryEnergySpeedWindow)
$launchRounds = @(
    @{ Name = 'Tutorial'; Mass = 2.0; Stop = 1.4; Safe = 18.0; MinE = 9.0; BestPad = 1.2; BadPad = 1.6 },
    @{ Name = 'Beg1'; Mass = 2.0; Stop = 1.3; Safe = 18.0; MinE = 9.0; BestPad = 1.2; BadPad = 1.6 },
    @{ Name = 'Beg2'; Mass = 3.0; Stop = 1.1; Safe = 24.0; MinE = 12.0; BestPad = 1.0; BadPad = 1.4 },
    @{ Name = 'Beg3'; Mass = 4.0; Stop = 1.6; Safe = 25.0; MinE = 18.0; BestPad = 1.6; BadPad = 0.0 },
    @{ Name = 'Exp1'; Mass = 2.0; Stop = 1.3; Safe = 16.0; MinE = 10.0; BestPad = 1.2; BadPad = 1.6 },
    @{ Name = 'Exp2'; Mass = 3.0; Stop = 1.1; Safe = 22.0; MinE = 13.5; BestPad = 1.0; BadPad = 1.4 },
    @{ Name = 'Exp3'; Mass = 4.0; Stop = 1.6; Safe = 22.0; MinE = 20.0; BestPad = 1.6; BadPad = 0.0 }
)
foreach ($r in $launchRounds) {
    $vMin = [single]0; $vMax = [single]0
    Assert-True ([PhysicsImpactRules]::TryEnergySpeedWindow($r.Mass, $r.BestPad, $r.Stop, $r.Safe, $r.MinE, [ref]$vMin, [ref]$vMax)) "Launch round $($r.Name) best cushion should have a valid speed window."
    Assert-True ($vMin -ge 1.5 -and $vMax -le 5.5 -and ($vMax - $vMin) -ge 0.7) "Launch round $($r.Name) speed window [$vMin, $vMax] must fit gauge comfortably."
    $midV = [single](0.5 * ($vMin + $vMax))
    $k = [single]0; $f = [single]0
    $eOut = [PhysicsImpactRules]::EvaluateEnergyLaunch($r.Mass, $midV, $r.BestPad, $r.Stop, $r.Safe, $r.MinE, [ref]$k, [ref]$f)
    Assert-True ($eOut -eq [PhysicsEnergyOutcome]::Safe) "Launch round $($r.Name) midpoint launch should be Safe (got $eOut)."
    if ($r.BadPad -gt 0) {
        $badOut = [PhysicsImpactRules]::EvaluateEnergyLaunch($r.Mass, $midV, $r.BadPad, $r.Stop, $r.Safe, $r.MinE, [ref]$k, [ref]$f)
        Assert-True ($badOut -eq [PhysicsEnergyOutcome]::OverDistance) "Launch round $($r.Name) over-length cushion should return OverDistance."
    }
}

$k = [single]0; $f = [single]0
Assert-True (([PhysicsImpactRules]::EvaluateEnergyLaunch(2.0, 2.0, 1.2, 1.4, 18.0, 9.0, [ref]$k, [ref]$f)) -eq [PhysicsEnergyOutcome]::TooSlow) 'Energy below MinEnergy should return TooSlow.'
Assert-Near $k 4.0 'Kinetic energy for 2 kg at 2 m/s is 4 J.'
Assert-True (([PhysicsImpactRules]::EvaluateEnergyLaunch(2.0, 5.2, 1.2, 1.4, 18.0, 9.0, [ref]$k, [ref]$f)) -eq [PhysicsEnergyOutcome]::OverForce) 'Average force above SafeForce should return OverForce.'
Assert-True (([PhysicsImpactRules]::EvaluateEnergyLaunch(0, 3.5, 1.2, 1.4, 18.0, 9.0, [ref]$k, [ref]$f)) -eq [PhysicsEnergyOutcome]::Invalid) 'Invalid mass in EvaluateEnergyLaunch should return Invalid.'

'PhysicsImpactRules: Mode 0 (cushion), Mode 1 (brake F-t), and Mode 2 (energy-work launch) assertions passed.'
