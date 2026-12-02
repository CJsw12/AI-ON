using System;

public enum PhysicsBrakeOutcome
{
    Running,
    SafeStop,
    OverForce,
    OverDistance,
    Invalid
}

public enum PhysicsEnergyOutcome
{
    Safe,
    TooSlow,
    OverForce,
    OverDistance,
    Invalid
}

// Deterministic one-dimensional mechanics models shared by story, practice, and offline tests.
// Keep C# 5 compatible so Windows PowerShell Add-Type tests compile directly.
public static class PhysicsImpactRules
{
    public static bool TryEvaluate(float massKg, float speedMps, float cushionMeters,
        float stopDistanceMeters, float maxForceNewtons, out float averageForceNewtons)
    {
        averageForceNewtons = 0;
        if (!IsFinite(massKg) || !IsFinite(speedMps) || !IsFinite(cushionMeters) ||
            !IsFinite(stopDistanceMeters) || !IsFinite(maxForceNewtons) ||
            massKg <= 0 || speedMps <= 0 || cushionMeters <= 0 ||
            stopDistanceMeters <= 0 || maxForceNewtons <= 0)
            return false;

        // Uniform deceleration from v0 to rest gives t = 2d/v0, then Favg = dp/t.
        double force = (double)massKg * speedMps * speedMps / (2.0 * cushionMeters);
        if (double.IsNaN(force) || double.IsInfinity(force) || force > float.MaxValue)
            return false;

        averageForceNewtons = (float)force;
        return cushionMeters <= stopDistanceMeters && averageForceNewtons <= maxForceNewtons;
    }

    // Mode 1 (Optics Lab): real-time brake pressure control with live F-t impulse tracking
    // and a brief overload grace window so tiny momentary spikes warn instead of instant-failing.
    public static PhysicsBrakeOutcome StepBrake(
        float massKg, float stopDistanceMeters, float maxForceNewtons,
        float rampUpNps, float rampDownNps, bool braking, float dtSeconds,
        float overloadGraceSeconds,
        ref float positionMeters, ref float speedMps, ref float currentForceNewtons,
        ref float peakForceNewtons, ref float impulseNs, ref float overloadSeconds)
    {
        if (!IsFinite(massKg) || !IsFinite(stopDistanceMeters) || !IsFinite(maxForceNewtons) ||
            !IsFinite(rampUpNps) || !IsFinite(rampDownNps) || !IsFinite(dtSeconds) ||
            !IsFinite(overloadGraceSeconds) || !IsFinite(overloadSeconds) ||
            !IsFinite(positionMeters) || !IsFinite(speedMps) || !IsFinite(currentForceNewtons) ||
            !IsFinite(peakForceNewtons) || !IsFinite(impulseNs) ||
            massKg <= 0 || stopDistanceMeters <= 0 || maxForceNewtons <= 0 ||
            rampUpNps <= 0 || rampDownNps <= 0 || dtSeconds < 0 || overloadGraceSeconds < 0)
            return PhysicsBrakeOutcome.Invalid;

        if (dtSeconds == 0)
            return PhysicsBrakeOutcome.Running;

        double dt = dtSeconds > 0.05f ? 0.05 : (double)dtSeconds;
        double f0 = currentForceNewtons;
        double f1 = f0 + (braking ? (double)rampUpNps : -(double)rampDownNps) * dt;
        double cap = (double)maxForceNewtons * 1.35;
        if (f1 < 0.0) f1 = 0.0;
        if (f1 > cap) f1 = cap;

        double fAvg = 0.5 * (f0 + f1);
        double peak = f1 > peakForceNewtons ? f1 : peakForceNewtons;
        currentForceNewtons = (float)f1;
        peakForceNewtons = (float)peak;

        if (f1 > (double)maxForceNewtons)
        {
            overloadSeconds = (float)(overloadSeconds + dt);
            if (overloadSeconds >= overloadGraceSeconds)
                return PhysicsBrakeOutcome.OverForce;
        }
        else if (overloadSeconds > 0f)
        {
            double next = overloadSeconds - dt * 1.5;
            overloadSeconds = next > 0.0 ? (float)next : 0f;
        }

        double decel = fAvg / (double)massKg;
        double v0 = speedMps;
        double dv = decel * dt;
        if (v0 <= dv)
        {
            double stopDt = decel > 1e-6 ? v0 / decel : 0.0;
            positionMeters = (float)(positionMeters + 0.5 * v0 * stopDt);
            impulseNs = (float)(impulseNs + fAvg * stopDt);
            speedMps = 0f;
            return positionMeters <= stopDistanceMeters
                ? PhysicsBrakeOutcome.SafeStop
                : PhysicsBrakeOutcome.OverDistance;
        }

        double v1 = v0 - dv;
        positionMeters = (float)(positionMeters + 0.5 * (v0 + v1) * dt);
        speedMps = (float)v1;
        impulseNs = (float)(impulseNs + fAvg * dt);

        if (positionMeters > stopDistanceMeters)
            return PhysicsBrakeOutcome.OverDistance;

        return PhysicsBrakeOutcome.Running;
    }

    // Mode 2 (Festival Stage): work-energy theorem launch (K = 1/2 m v^2 = W = Favg * d).
    public static PhysicsEnergyOutcome EvaluateEnergyLaunch(
        float massKg, float launchSpeedMps, float cushionMeters,
        float stopDistanceMeters, float maxForceNewtons, float minKineticEnergyJoules,
        out float kineticEnergyJoules, out float averageForceNewtons)
    {
        kineticEnergyJoules = 0f;
        averageForceNewtons = 0f;
        if (!IsFinite(massKg) || !IsFinite(launchSpeedMps) || !IsFinite(cushionMeters) ||
            !IsFinite(stopDistanceMeters) || !IsFinite(maxForceNewtons) || !IsFinite(minKineticEnergyJoules) ||
            massKg <= 0 || launchSpeedMps <= 0 || cushionMeters <= 0 ||
            stopDistanceMeters <= 0 || maxForceNewtons <= 0 || minKineticEnergyJoules <= 0)
            return PhysicsEnergyOutcome.Invalid;

        double k = 0.5 * (double)massKg * launchSpeedMps * launchSpeedMps;
        double f = k / (double)cushionMeters;
        if (double.IsNaN(k) || double.IsInfinity(k) || k > float.MaxValue ||
            double.IsNaN(f) || double.IsInfinity(f) || f > float.MaxValue)
            return PhysicsEnergyOutcome.Invalid;

        kineticEnergyJoules = (float)k;
        averageForceNewtons = (float)f;

        if (cushionMeters > stopDistanceMeters)
            return PhysicsEnergyOutcome.OverDistance;
        if (kineticEnergyJoules < minKineticEnergyJoules)
            return PhysicsEnergyOutcome.TooSlow;
        if (averageForceNewtons > maxForceNewtons)
            return PhysicsEnergyOutcome.OverForce;

        return PhysicsEnergyOutcome.Safe;
    }

    // Computes the safe launch speed interval [minSpeed, maxSpeed] for a chosen cushion.
    public static bool TryEnergySpeedWindow(
        float massKg, float cushionMeters, float stopDistanceMeters,
        float maxForceNewtons, float minKineticEnergyJoules,
        out float minSpeedMps, out float maxSpeedMps)
    {
        minSpeedMps = 0f;
        maxSpeedMps = 0f;
        if (!IsFinite(massKg) || !IsFinite(cushionMeters) || !IsFinite(stopDistanceMeters) ||
            !IsFinite(maxForceNewtons) || !IsFinite(minKineticEnergyJoules) ||
            massKg <= 0 || cushionMeters <= 0 || stopDistanceMeters <= 0 ||
            maxForceNewtons <= 0 || minKineticEnergyJoules <= 0)
            return false;

        if (cushionMeters > stopDistanceMeters)
            return false;

        double maxEnergy = (double)maxForceNewtons * cushionMeters;
        if (maxEnergy < minKineticEnergyJoules)
            return false;

        minSpeedMps = (float)Math.Sqrt(2.0 * minKineticEnergyJoules / massKg);
        maxSpeedMps = (float)Math.Sqrt(2.0 * maxEnergy / massKg);
        return true;
    }

    static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
