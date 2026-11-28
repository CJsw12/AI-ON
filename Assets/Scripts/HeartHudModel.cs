using System;

public enum HeartHudState { Hidden, Valid, OffBody, Disconnected }

public static class HeartHudModel
{
    public static HeartHudState State(HeartRateTracker tracker, double now)
    {
        if (tracker == null || tracker.Received == 0) return HeartHudState.Hidden;
        if (!tracker.HasSignal(now)) return HeartHudState.Disconnected;
        return tracker.Valid(now) ? HeartHudState.Valid : HeartHudState.OffBody;
    }

    public static double AdvancePhase(double phase, double elapsed, double bpm)
    {
        if (elapsed < 0 || double.IsNaN(elapsed) || double.IsInfinity(elapsed) ||
            bpm <= 0 || double.IsNaN(bpm) || double.IsInfinity(bpm)) return phase;
        return (phase + elapsed * bpm / 60.0) % 1.0;
    }

    public static double Pulse(double phase, bool effects)
    {
        if (!effects) return 1;
        phase %= 1.0;
        if (phase < 0) phase += 1;
        return 1 + 0.22 * Beat(phase, 0.13, 0.13) + 0.12 * Beat(phase, 0.39, 0.12);
    }

    public static double SubstituteBpm(double lastBpm, double elapsed)
    {
        return lastBpm + Math.Sin(elapsed * 0.73) + Math.Sin(elapsed * 0.31);
    }

    static double Beat(double phase, double center, double width)
    {
        double distance = Math.Abs(phase - center) / width;
        return distance >= 1 ? 0 : (1 + Math.Cos(Math.PI * distance)) * 0.5;
    }

    public static int ColorRgb(HeartHudState state, HeartLevel level)
    {
        if (state != HeartHudState.Valid) return 0x888888;
        if (level == HeartLevel.High) return 0xb51f42;
        if (level == HeartLevel.Elevated) return 0xe0457b;
        return 0xff8fb1;
    }
}

/// <summary>Display-only history; never changes the receiver's tracker.</summary>
public sealed class HeartHudDisplay
{
    public HeartHudState State { get; private set; }
    public double Bpm { get; private set; }
    public HeartLevel Level { get; private set; }
    public double Phase { get; private set; }
    long observedReceived;
    bool hasValid, hasTime;
    double lastValidBpm, lastValidTime, previousTime;
    HeartLevel lastValidLevel;

    public void Update(HeartRateTracker tracker, double now)
    {
        HeartHudState actual = HeartHudModel.State(tracker, now);
        if (tracker != null && tracker.Received != observedReceived)
        {
            observedReceived = tracker.Received;
            if (actual == HeartHudState.Valid)
            {
                hasValid = true;
                lastValidBpm = tracker.Bpm;
                lastValidTime = now;
                lastValidLevel = tracker.Level(now);
            }
        }
        State = actual;
        if (actual == HeartHudState.Valid)
        {
            Bpm = tracker.Bpm;
            Level = tracker.Level(now);
            lastValidLevel = Level;
        }
        else if (hasValid && now >= lastValidTime && now - lastValidTime <= 30)
        {
            State = HeartHudState.Valid;
            Bpm = HeartHudModel.SubstituteBpm(lastValidBpm, now - lastValidTime);
            Level = lastValidLevel;
        }
        if (hasTime && State == HeartHudState.Valid)
            Phase = HeartHudModel.AdvancePhase(Phase, now - previousTime, Math.Round(Bpm));
        previousTime = now;
        hasTime = true;
    }
}
